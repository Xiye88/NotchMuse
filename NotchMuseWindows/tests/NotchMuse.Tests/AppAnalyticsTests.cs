using System.Text.Json;
using NotchMuse.Core;
using Xunit;

namespace NotchMuse.Tests;

public sealed class AppAnalyticsTests
{
    [Theory]
    [InlineData("app_launched")]
    [InlineData("player_active")]
    [InlineData("lyrics_match_result")]
    [InlineData("display_mode_changed")]
    [InlineData("feature_used")]
    [InlineData("app_active_heartbeat")]
    [InlineData("update_checked")]
    [InlineData("announcement_opened")]
    [InlineData("support_window_opened")]
    public void AllowlistedEventsSerializeWindowsPrivacyProperties(string eventName)
    {
        var payload = AppAnalytics.BuildPayload(eventName, Guid.NewGuid(), "0.9.0");
        Assert.NotNull(payload);
        using var doc = JsonDocument.Parse(payload);
        var root = doc.RootElement;
        var properties = root.GetProperty("properties");

        Assert.Equal(eventName, root.GetProperty("event").GetString());
        Assert.StartsWith("win_", root.GetProperty("distinct_id").GetString());
        Assert.Equal("windows", properties.GetProperty("platform").GetString());
        Assert.True(properties.GetProperty("$geoip_disable").GetBoolean());
        Assert.False(properties.GetProperty("$process_person_profile").GetBoolean());
    }

    [Fact]
    public void UnknownEventsReturnNoPayload()
    {
        Assert.Null(AppAnalytics.BuildPayload("unknown_event", Guid.NewGuid(), "0.9.0"));
    }

    [Theory]
    [InlineData(false, false)]
    [InlineData(true, true)]
    public async Task OptOutAndAuditModeSkipPayloadSending(bool isEnabled, bool isAuditMode)
    {
        using var analytics = new AppAnalytics("0.9.0",
            () => throw new InvalidOperationException("Suppressed capture must not request an ID."),
            isAuditMode: isAuditMode);
        analytics.IsEnabled = isEnabled;

        Assert.False(analytics.IsEnabled);
        await analytics.CaptureAsync("app_launched");
    }

    [Fact]
    public void PayloadExcludesSongMetadataAndLyricText()
    {
        var payload = AppAnalytics.BuildPayload("lyrics_match_result", Guid.NewGuid(), "0.9.0",
            new Dictionary<string, object>
            {
                ["outcome"] = "match",
                ["title"] = "Private track",
                ["artist"] = "Private artist",
                ["lyric"] = "Private line",
                ["lyrics"] = "Private lyrics"
            });
        Assert.NotNull(payload);
        using var doc = JsonDocument.Parse(payload);
        var properties = doc.RootElement.GetProperty("properties");

        Assert.Equal("match", properties.GetProperty("outcome").GetString());
        Assert.DoesNotContain(properties.EnumerateObject(), property =>
            property.Name is "title" or "artist" or "lyric" or "lyrics");
        Assert.DoesNotContain("Private", payload);
    }
}
