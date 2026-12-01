using MediaBrowser.Model.Plugins;

namespace Jellyfin.Plugin.JellyTwiggy.Configuration;

/// <summary>Server-wide plugin configuration, edited by admins on the plugin page.</summary>
public class PluginConfiguration : BasePluginConfiguration
{
    /// <summary>Gets or sets a value indicating whether quality, audio and rating badges are shown on posters.</summary>
    public bool EnablePosterBadges { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether the active streams header button is shown.</summary>
    public bool EnableActiveStreams { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether the active sessions button ring spins while something plays.</summary>
    public bool AnimateActiveStreams { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether the "Watched by" row is shown on item pages.</summary>
    public bool EnableWatchedBy { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether the admin dashboard customizations are enabled.</summary>
    public bool EnableDashboard { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether item pages are restyled (track selects, age rating).</summary>
    public bool TweakItemPage { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether the player volume is shown only in the bottom bar.</summary>
    public bool TweakPlayer { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether cards get badge depth, stream backdrops and the watched circle.</summary>
    public bool StyleCards { get; set; } = true;

    /// <summary>Gets or sets a value indicating whether the «Themed» and «Best» collections are managed.</summary>
    public bool EnablePicks { get; set; } = true;

    /// <summary>Gets or sets the libraries whose films may appear in the collections.</summary>
    public Guid[] PickSourceLibraries { get; set; } = [];

    /// <summary>Gets or sets a value indicating whether sessions with no playback progress are stopped automatically.</summary>
    public bool EnableInactiveSessionCleanup { get; set; } = true;

    /// <summary>Gets or sets how many minutes a session may remain at the same playback position (1–1440).</summary>
    public int InactiveSessionTimeoutMinutes { get; set; } = 120;

    /// <summary>Gets or sets the ids of themes and tops that are never picked.</summary>
    public string[] DisabledPicks { get; set; } = [];
}
