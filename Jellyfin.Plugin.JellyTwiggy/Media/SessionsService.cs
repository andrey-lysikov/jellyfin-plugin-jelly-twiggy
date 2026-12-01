using System.Collections.Concurrent;
using Jellyfin.Plugin.JellyTwiggy.Handoff;
using MediaBrowser.Controller.Library;
using MediaBrowser.Controller.MediaEncoding;
using MediaBrowser.Controller.Session;
using MediaBrowser.Model.Session;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.JellyTwiggy.Media;

/// <summary>A client session, playing or idle.</summary>
public class SessionDto
{
    /// <summary>Gets or sets the session id.</summary>
    public string Id { get; set; } = string.Empty;

    /// <summary>Gets or sets the user id.</summary>
    public Guid UserId { get; set; }

    /// <summary>Gets or sets the user name.</summary>
    public string? UserName { get; set; }

    /// <summary>Gets or sets the user's avatar tag.</summary>
    public string? UserImageTag { get; set; }

    /// <summary>Gets or sets the client app name.</summary>
    public string? Client { get; set; }

    /// <summary>Gets or sets the device id.</summary>
    public string? DeviceId { get; set; }

    /// <summary>Gets or sets the device name.</summary>
    public string? DeviceName { get; set; }

    /// <summary>Gets or sets the remote address. Admins only.</summary>
    public string? RemoteEndPoint { get; set; }

    /// <summary>Gets or sets the last activity time.</summary>
    public DateTime LastActivityDate { get; set; }

    /// <summary>Gets or sets a value indicating whether the viewer can continue this playback on their own device.</summary>
    public bool CanTakeOver { get; set; }

    /// <summary>Gets or sets what is playing, or null for an idle session.</summary>
    public NowPlayingDto? NowPlaying { get; set; }
}

/// <summary>What a session is playing.</summary>
public class NowPlayingDto
{
    /// <summary>Gets or sets the item id.</summary>
    public Guid ItemId { get; set; }

    /// <summary>Gets or sets the item name.</summary>
    public string? Name { get; set; }

    /// <summary>Gets or sets the series name for episodes.</summary>
    public string? SeriesName { get; set; }

    /// <summary>Gets or sets the season number.</summary>
    public int? SeasonNumber { get; set; }

    /// <summary>Gets or sets the episode number.</summary>
    public int? EpisodeNumber { get; set; }

    /// <summary>Gets or sets the album for audio.</summary>
    public string? Album { get; set; }

    /// <summary>Gets or sets the artists for audio.</summary>
    public string? Artists { get; set; }

    /// <summary>Gets or sets the production year.</summary>
    public int? Year { get; set; }

    /// <summary>Gets or sets the id of the item whose primary image to show (series poster for episodes).</summary>
    public Guid ImageItemId { get; set; }

    /// <summary>Gets or sets the runtime.</summary>
    public long? RunTimeTicks { get; set; }

    /// <summary>Gets or sets the playback position.</summary>
    public long? PositionTicks { get; set; }

    /// <summary>Gets or sets a value indicating whether playback is paused.</summary>
    public bool IsPaused { get; set; }

    /// <summary>Gets or sets the bitrate sent to the client: the transcode's, or the file's for direct play.</summary>
    public int? Bitrate { get; set; }

    /// <summary>Gets or sets the play method.</summary>
    public string? PlayMethod { get; set; }
}

/// <summary>Lists client sessions.</summary>
public sealed class SessionsService : IDisposable
{
    private readonly ISessionManager _sessionManager;
    private readonly ITranscodeManager _transcodeManager;
    private readonly ILogger<SessionsService> _logger;
    private readonly SemaphoreSlim _stopLock = new(1, 1);

    // When each session started (or resumed) its current item: playing cards keep their place by it.
    private readonly ConcurrentDictionary<string, (Guid ItemId, DateTime StartedUtc, bool Paused)> _started = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, PlaybackInactivity> _inactivity = new(StringComparer.Ordinal);
    private readonly ConcurrentDictionary<string, string> _playSessions = new(StringComparer.Ordinal);

    /// <summary>Initializes a new instance of the <see cref="SessionsService"/> class.</summary>
    public SessionsService(ISessionManager sessionManager, ITranscodeManager transcodeManager, ILogger<SessionsService> logger)
    {
        _sessionManager = sessionManager;
        _transcodeManager = transcodeManager;
        _logger = logger;
        _sessionManager.PlaybackStart += OnPlaybackStart;
    }

    /// <inheritdoc />
    public void Dispose()
    {
        _sessionManager.PlaybackStart -= OnPlaybackStart;
        _sessionManager.PlaybackProgress -= OnPlaybackProgress;
    }

    /// <summary>Starts listening for playback reports that carry the play-session id.</summary>
    public void StartCleanupTracking() => _sessionManager.PlaybackProgress += OnPlaybackProgress;

    /// <summary>Gets sessions: all of them for an admin, only the viewer's own otherwise.</summary>
    public List<SessionDto> GetSessions(Guid viewerId, string? viewerDeviceId, bool handoff, bool isAdmin, bool playingOnly, TimeSpan activeWithin)
    {
        var now = DateTime.UtcNow;
        var since = now - activeWithin;
        var all = _sessionManager.Sessions.ToList();
        ForgetEnded(all);
        return all
            .Where(s => s.UserId != Guid.Empty && (isAdmin || s.UserId == viewerId))
            .Where(s => s.NowPlayingItem is not null || (!playingOnly && s.LastActivityDate >= since))
            .Select(s =>
            {
                var dto = ToDto(s, isAdmin);
                dto.CanTakeOver = handoff && HandoffRules.WhyNotTakeover(JellyfinHandoffSessions.ToHandoff(s), viewerId, viewerDeviceId, now) is null;
                return (Dto: dto, Started: dto.NowPlaying is { } playing ? StartedAt(s.Id, playing.ItemId, playing.IsPaused, now) : DateTime.MaxValue);
            })
            // Playing first, the earliest start on top; a new item or a resume after pause moves the card down.
            .OrderBy(x => x.Started)
            .ThenByDescending(x => x.Dto.LastActivityDate)
            .Select(x => x.Dto)
            .ToList();
    }

    /// <summary>Stops what a session plays: an admin may stop any session, other users only their own.</summary>
    /// <returns>True when the stop was processed; false when the session is gone, idle or not the viewer's to stop.</returns>
    public async Task<bool> StopSession(Guid viewerId, string? viewerDeviceId, bool isAdmin, string sessionId, CancellationToken cancellationToken)
    {
        var sessions = _sessionManager.Sessions.ToList();
        var target = sessions.FirstOrDefault(s => string.Equals(s.Id, sessionId, StringComparison.Ordinal));
        if (target is null || target.NowPlayingItem is null || (!isAdmin && target.UserId != viewerId))
        {
            return false;
        }

        // The server wants a controlling session: the viewer's own device, else the target itself (as handoff does).
        var own = sessions
            .Where(s => s.UserId == viewerId && string.Equals(s.DeviceId, viewerDeviceId, StringComparison.Ordinal))
            .MaxBy(s => s.LastActivityDate);
        if (target.SupportsRemoteControl)
        {
            await _sessionManager.SendPlaystateCommand(own?.Id ?? target.Id, target.Id, new PlaystateRequest { Command = PlaystateCommand.Stop }, cancellationToken).ConfigureAwait(false);
        }

        // A frozen client may never acknowledge the WebSocket command. Stop its server-side playback too.
        await _stopLock.WaitAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            if (target.NowPlayingItem is not null)
            {
                await ForceStop(target, cancellationToken).ConfigureAwait(false);
            }
        }
        finally
        {
            _stopLock.Release();
        }

        return true;
    }

    /// <summary>Stops sessions whose playback position has not changed for the configured time, including paused playback.</summary>
    public async Task CleanupInactiveSessions(Configuration.PluginConfiguration? configuration, CancellationToken cancellationToken)
    {
        if (StaleSessions.ConfiguredTimeout(configuration) is not { } timeout)
        {
            return;
        }

        var now = DateTime.UtcNow;
        var sessions = _sessionManager.Sessions.ToList();
        foreach (var session in sessions)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (session.NowPlayingItem is not { } item)
            {
                _inactivity.TryRemove(session.Id, out _);
                continue;
            }

            var state = session.PlayState;
            var inactive = _inactivity.AddOrUpdate(
                session.Id,
                new PlaybackInactivity(item.Id, state?.PositionTicks ?? 0, now),
                (_, previous) => previous.ItemId == item.Id && previous.PositionTicks == (state?.PositionTicks ?? 0)
                    ? previous
                    : new PlaybackInactivity(item.Id, state?.PositionTicks ?? 0, now));
            if (!StaleSessions.IsExpired(inactive.SinceUtc, now, timeout))
            {
                continue;
            }

            _logger.LogInformation("Jelly Twiggy: stopping session {SessionId}: playback position has not changed for {Minutes} minutes", session.Id, timeout.TotalMinutes);
            await _stopLock.WaitAsync(cancellationToken).ConfigureAwait(false);
            try
            {
                // A manual stop may have finished this session while the sweep was waiting.
                if (session.NowPlayingItem is not null)
                {
                    await ForceStop(session, cancellationToken).ConfigureAwait(false);
                }
            }
            finally
            {
                _stopLock.Release();
            }
        }

        var playing = sessions.Where(s => s.NowPlayingItem is not null).Select(s => s.Id).ToHashSet(StringComparer.Ordinal);
        foreach (var id in _inactivity.Keys.Where(id => !playing.Contains(id)))
        {
            _inactivity.TryRemove(id, out _);
        }
    }

    private async Task ForceStop(SessionInfo session, CancellationToken cancellationToken)
    {
        var item = session.NowPlayingItem;
        var playState = session.PlayState;
        _playSessions.TryGetValue(session.Id, out var playSessionId);
        _inactivity.TryRemove(session.Id, out _);
        _started.TryRemove(session.Id, out _);
        _playSessions.TryRemove(session.Id, out _);
        try
        {
            if (item is not null)
            {
                // The same server path as a client's stop report: save resume state,
                // clear NowPlaying and notify the history tracker and other listeners.
                await _sessionManager.OnPlaybackStopped(new PlaybackStopInfo
                {
                    SessionId = session.Id,
                    ItemId = item.Id,
                    PositionTicks = playState?.PositionTicks ?? 0,
                    MediaSourceId = playState?.MediaSourceId,
                    LiveStreamId = playState?.LiveStreamId,
                    PlaySessionId = playSessionId,
                    Failed = false
                }).ConfigureAwait(false);
            }
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Jelly Twiggy: failed to finish server-side playback for session {SessionId}", session.Id);
        }

        try
        {
            // Stop every transcode for this device, not only the last reported one: a hung client
            // can leave an older HLS job behind after switching items.
            if (!string.IsNullOrEmpty(session.DeviceId))
            {
                await _transcodeManager.KillTranscodingJobs(session.DeviceId, null, _ => true).ConfigureAwait(false);
            }

            _sessionManager.ClearTranscodingInfo(session.DeviceId);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Jelly Twiggy: failed to kill transcoding for session {SessionId}", session.Id);
        }
    }

    private sealed record PlaybackInactivity(Guid ItemId, long PositionTicks, DateTime SinceUtc);

    // Sessions playing since before the plugin loaded count from the first time they are seen.
    private DateTime StartedAt(string sessionId, Guid itemId, bool paused, DateTime now)
    {
        var entry = _started.AddOrUpdate(
            sessionId,
            (itemId, now, paused),
            (_, old) => old.ItemId != itemId || (old.Paused && !paused) ? (itemId, now, paused) : old with { Paused = paused });
        return entry.StartedUtc;
    }

    private void ForgetEnded(List<SessionInfo> sessions)
    {
        var alive = sessions.Where(s => s.NowPlayingItem is not null).Select(s => s.Id).ToHashSet(StringComparer.Ordinal);
        foreach (var id in _started.Keys.Where(id => !alive.Contains(id)))
        {
            _started.TryRemove(id, out _);
        }
    }

    private void OnPlaybackStart(object? sender, PlaybackProgressEventArgs e)
    {
        if (e.Session?.Id is { } id && e.Item is { } item)
        {
            _started[id] = (item.Id, DateTime.UtcNow, false);
        }
    }

    private void OnPlaybackProgress(object? sender, PlaybackProgressEventArgs e)
    {
        if (e.Session?.Id is not { } id)
        {
            return;
        }

        if (!string.IsNullOrEmpty(e.PlaySessionId))
        {
            _playSessions[id] = e.PlaySessionId;
        }

        // Jellyfin's automatic progress advances the position even when the client is frozen.
        // Only a real client report proves that playback is alive.
        if (!e.IsAutomated)
        {
            _inactivity.TryRemove(id, out _);
        }
    }

    private static SessionDto ToDto(SessionInfo session, bool isAdmin)
    {
        return new SessionDto
        {
            Id = session.Id,
            UserId = session.UserId,
            UserName = session.UserName,
            UserImageTag = session.UserPrimaryImageTag,
            Client = session.Client,
            DeviceId = session.DeviceId,
            DeviceName = session.DeviceName,
            RemoteEndPoint = isAdmin ? session.RemoteEndPoint : null,
            LastActivityDate = session.LastActivityDate,
            NowPlaying = session.NowPlayingItem is { } item
                ? new NowPlayingDto
                {
                    ItemId = item.Id,
                    Name = item.Name,
                    SeriesName = item.SeriesName,
                    SeasonNumber = item.ParentIndexNumber,
                    EpisodeNumber = item.IndexNumber,
                    Album = item.Album,
                    Artists = item.Artists is { Count: > 0 } ? string.Join(", ", item.Artists) : null,
                    Year = item.ProductionYear,
                    ImageItemId = item.SeriesId ?? item.AlbumId ?? item.Id,
                    RunTimeTicks = item.RunTimeTicks,
                    PositionTicks = session.PlayState?.PositionTicks,
                    IsPaused = session.PlayState?.IsPaused ?? false,
                    PlayMethod = session.PlayState?.PlayMethod?.ToString(),
                    Bitrate = session.PlayState?.PlayMethod == PlayMethod.Transcode
                        ? session.TranscodingInfo?.Bitrate
                        : session.FullNowPlayingItem?.TotalBitrate
                }
                : null
        };
    }
}
