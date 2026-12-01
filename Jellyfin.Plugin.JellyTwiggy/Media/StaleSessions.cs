using Jellyfin.Plugin.JellyTwiggy.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Jellyfin.Plugin.JellyTwiggy.Media;

/// <summary>Stops server-side playback when a client has not moved its position for two hours.</summary>
public sealed class StaleSessions : BackgroundService
{
    /// <summary>Gets the timeout used by the periodic cleanup; disabled or invalid settings return null.</summary>
    public static TimeSpan? ConfiguredTimeout(PluginConfiguration? configuration)
    {
        if (configuration?.EnableInactiveSessionCleanup != true)
        {
            return null;
        }

        var minutes = configuration.InactiveSessionTimeoutMinutes;
        if (minutes is < 1 or > 1440)
        {
            // Protect old or hand-edited configuration files from an unexpectedly aggressive timeout.
            minutes = 120;
        }

        return TimeSpan.FromMinutes(minutes);
    }

    /// <summary>True when the same playback position has been held for the configured timeout.</summary>
    public static bool IsExpired(DateTime sinceUtc, DateTime nowUtc, TimeSpan timeout) => nowUtc - sinceUtc >= timeout;

    private static readonly TimeSpan SweepInterval = TimeSpan.FromMinutes(1);

    private readonly SessionsService _sessions;
    private readonly ILogger<StaleSessions> _logger;

    /// <summary>Initializes a new instance of the <see cref="StaleSessions"/> class.</summary>
    public StaleSessions(SessionsService sessions, ILogger<StaleSessions> logger)
    {
        _sessions = sessions;
        _logger = logger;
    }

    /// <inheritdoc />
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _sessions.StartCleanupTracking();
        // Tracking runs even when cleanup is disabled, so enabling it does not need a server restart.
        // Existing sessions start their inactivity window when the server starts.
        await Sweep(stoppingToken).ConfigureAwait(false);
        using var timer = new PeriodicTimer(SweepInterval);
        try
        {
            while (await timer.WaitForNextTickAsync(stoppingToken).ConfigureAwait(false))
            {
                await Sweep(stoppingToken).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Normal shutdown.
        }
    }

    private async Task Sweep(CancellationToken cancellationToken)
    {
        try
        {
            await _sessions.CleanupInactiveSessions(Plugin.Instance?.Configuration, cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            // Normal shutdown.
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Jelly Twiggy: inactive session cleanup failed");
        }
    }
}
