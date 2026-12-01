using Jellyfin.Plugin.JellyTwiggy.Configuration;
using Jellyfin.Plugin.JellyTwiggy.Media;
using Xunit;

namespace Jellyfin.Plugin.JellyTwiggy.Tests;

public class StaleSessionsTests
{
    [Fact]
    public void CleanupDefaultsToEnabledAnd120Minutes()
    {
        Assert.Equal(TimeSpan.FromMinutes(120), StaleSessions.ConfiguredTimeout(new PluginConfiguration()));
    }

    [Fact]
    public void CleanupCanBeDisabledWithoutRestart()
    {
        Assert.Null(StaleSessions.ConfiguredTimeout(new PluginConfiguration { EnableInactiveSessionCleanup = false }));
    }

    [Theory]
    [InlineData(0, 120)]
    [InlineData(30, 30)]
    [InlineData(2000, 120)]
    public void InvalidTimeoutFallsBackToTwoHours(int configured, int expected)
    {
        Assert.Equal(TimeSpan.FromMinutes(expected), StaleSessions.ConfiguredTimeout(new PluginConfiguration { InactiveSessionTimeoutMinutes = configured }));
    }

    [Fact]
    public void SessionExpiresOnlyAtTheConfiguredTimeout()
    {
        var since = new DateTime(2026, 12, 1, 10, 0, 0, DateTimeKind.Utc);
        var timeout = TimeSpan.FromMinutes(30);
        Assert.False(StaleSessions.IsExpired(since, since + timeout - TimeSpan.FromSeconds(1), timeout));
        Assert.True(StaleSessions.IsExpired(since, since + timeout, timeout));
    }
}
