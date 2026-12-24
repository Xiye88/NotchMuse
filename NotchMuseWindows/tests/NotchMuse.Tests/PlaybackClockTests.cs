using System.IO;
using NotchMuse.Core;
using Xunit;

namespace NotchMuse.Tests;

public sealed class PlaybackClockTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 9, 0, 0, 0, TimeSpan.Zero);
    private static readonly Track Song = new("晴天", "周杰伦", "", 0);
    private static readonly TrackIdentity Identity = new(Song.Title, Song.Artist, "QQMusic.exe");

    [Fact]
    public void EstimatedStartupLeadOnlyAppliesToNetEase()
    {
        Assert.Equal(1.6, PlaybackClockTracker.EstimatedStartupLeadSeconds("netease"));
        foreach (var platform in new[] { "soda", "spotify", "qq", null })
            Assert.Equal(0, PlaybackClockTracker.EstimatedStartupLeadSeconds(platform));
    }

    [Fact]
    public void LocalCalibrationIsAllowedOnlyInEstimatedLocalModeWithoutPlayerSeek()
    {
        foreach (var mode in Enum.GetValues<ProgressMode>())
        foreach (var smtc in new[] { false, true })
        foreach (var bridge in new[] { false, true })
            Assert.Equal(mode == ProgressMode.EstimatedLocal && !smtc && !bridge,
                PlaybackClockTracker.CanCalibrateLocalTimeline(mode, smtc, bridge));

        var clock = new PlaybackClockTracker();
        clock.UpdateFromSmtc(Identity, true, 0, 0, 0, default, null, 180, Now, "Playing");
        clock.CalibrateTo(42, Now);
        Assert.Equal(45, clock.CurrentPosition(Now.AddSeconds(3), 180));
    }

    [Fact]
    public void UiTimelineBacksOffAfterThreeEmptyProbesAndRetriesOncePerMinute()
    {
        var backoff = new UiaEmptyProbeBackoff();
        HashSet<uint> pids = [100];

        for (var second = 0; second < 3; second++)
        {
            var now = TimeSpan.FromSeconds(second);
            Assert.False(backoff.ShouldSkipProbe(pids, now));
            Assert.Equal(second == 2, backoff.RecordProbe(hasVisibleWindows: true, hasSample: false, now));
        }

        Assert.True(backoff.ShouldSkipProbe(pids, TimeSpan.FromSeconds(2.5)));
        Assert.True(backoff.ShouldSkipProbe(pids, TimeSpan.FromSeconds(61.999)));
        var retryAt = TimeSpan.FromSeconds(62);
        Assert.False(backoff.ShouldSkipProbe(pids, retryAt));
        Assert.True(backoff.RecordProbe(hasVisibleWindows: true, hasSample: false, retryAt));
        Assert.True(backoff.ShouldSkipProbe(pids, TimeSpan.FromSeconds(121.999)));
        Assert.False(backoff.ShouldSkipProbe(pids, TimeSpan.FromSeconds(122)));
    }

    [Theory]
    [InlineData(true, true)]
    [InlineData(false, false)]
    public void UiTimelineSuccessOrNoVisibleWindowBreaksTheEmptyStreak(bool hasVisibleWindows, bool hasSample)
    {
        var backoff = new UiaEmptyProbeBackoff();
        HashSet<uint> pids = [100];
        Assert.False(backoff.ShouldSkipProbe(pids, TimeSpan.Zero));
        Assert.False(backoff.RecordProbe(true, false, TimeSpan.Zero));
        Assert.False(backoff.RecordProbe(true, false, TimeSpan.FromSeconds(1)));
        Assert.False(backoff.RecordProbe(hasVisibleWindows, hasSample, TimeSpan.FromSeconds(2)));
        Assert.False(backoff.RecordProbe(true, false, TimeSpan.FromSeconds(3)));
        Assert.False(backoff.RecordProbe(true, false, TimeSpan.FromSeconds(4)));
        Assert.True(backoff.RecordProbe(true, false, TimeSpan.FromSeconds(5)));

        var retryAt = TimeSpan.FromSeconds(65);
        Assert.False(backoff.ShouldSkipProbe(pids, retryAt));
        Assert.False(backoff.RecordProbe(hasVisibleWindows, hasSample, retryAt));
        Assert.False(backoff.RecordProbe(true, false, TimeSpan.FromSeconds(66)));
    }

    [Fact]
    public void UiTimelineProcessChangeCancelsBackoffAndStartsANewStreak()
    {
        var backoff = new UiaEmptyProbeBackoff();
        Assert.False(backoff.ShouldSkipProbe([100, 101], TimeSpan.Zero));
        Assert.False(backoff.RecordProbe(true, false, TimeSpan.Zero));
        Assert.False(backoff.RecordProbe(true, false, TimeSpan.FromSeconds(1)));
        Assert.True(backoff.RecordProbe(true, false, TimeSpan.FromSeconds(2)));

        Assert.True(backoff.ShouldSkipProbe([101, 100], TimeSpan.FromSeconds(3)));
        Assert.False(backoff.ShouldSkipProbe([101, 102], TimeSpan.FromSeconds(4)));
        Assert.False(backoff.RecordProbe(true, false, TimeSpan.FromSeconds(4)));
        Assert.False(backoff.RecordProbe(true, false, TimeSpan.FromSeconds(5)));
        Assert.True(backoff.RecordProbe(true, false, TimeSpan.FromSeconds(6)));
    }

    [Theory]
    [InlineData("00:00", 0)]
    [InlineData("1:23", 83)]
    [InlineData(" 1：02：03 ", 3723)]
    [InlineData("02:00:00", 7200)]
    public void UiClockParsesValidTimes(string text, double seconds) =>
        Assert.Equal(seconds, PlayerTimelineBridgeMath.ParseClockSeconds(text));

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("59")]
    [InlineData("60:00")]
    [InlineData("00:60")]
    [InlineData("1:60:02")]
    [InlineData("1:02:60")]
    [InlineData("1:2:03")]
    [InlineData("-1:00:00")]
    [InlineData("1:02:03:04")]
    [InlineData("01:2")]
    [InlineData("01:02 elapsed")]
    public void UiClockRejectsMalformedTimes(string? text) =>
        Assert.Null(PlayerTimelineBridgeMath.ParseClockSeconds(text));

    [Fact]
    public void UiTimelineExtractsUniqueCombinedPairedOrKnownDurationTimes()
    {
        Assert.Equal((83d, 225d), PlayerTimelineBridgeMath.ExtractTimelineFromTexts(
            [null, "播放", " 01：23 / 03:45 ", "01:23 / 03:45", "99:00"]));
        Assert.Equal((83d, 225d), PlayerTimelineBridgeMath.ExtractTimelineFromTexts(["01:23", "03:45"]));
        Assert.Equal((83d, 225d), PlayerTimelineBridgeMath.ExtractTimelineFromTexts(["01:23"], 225));
        Assert.Equal((15d, 15d), PlayerTimelineBridgeMath.ExtractTimelineFromTexts(["00:15", "00:15"]));
        Assert.Equal((7201d, 7200d), PlayerTimelineBridgeMath.ExtractTimelineFromTexts(["2:00:01 / 2:00:00"]));
    }

    [Fact]
    public void UiTimelineRejectsAmbiguityAndOutOfBoundsTimes()
    {
        Assert.Null(PlayerTimelineBridgeMath.ExtractTimelineFromTexts(["01:23 / 03:45", "01:24 / 03:45"]));
        Assert.Null(PlayerTimelineBridgeMath.ExtractTimelineFromTexts(["01:23", "03:45", "04:12"]));
        Assert.Null(PlayerTimelineBridgeMath.ExtractTimelineFromTexts(["01:23"]));
        Assert.Null(PlayerTimelineBridgeMath.ExtractTimelineFromTexts(["00:12"], 15));
        Assert.Null(PlayerTimelineBridgeMath.ExtractTimelineFromTexts(["00:00 / 00:14"]));
        Assert.Null(PlayerTimelineBridgeMath.ExtractTimelineFromTexts(["00:00 / 2:00:01"]));
        Assert.Null(PlayerTimelineBridgeMath.ExtractTimelineFromTexts(["03:47", "03:45"]));
        Assert.Null(PlayerTimelineBridgeMath.ExtractTimelineFromTexts(["01:23"], double.PositiveInfinity));
    }

    [Theory]
    [InlineData(75, 225, 220, 75)]
    [InlineData(63, 97, 95, 63)]
    [InlineData(75, 225, 0, 75)]
    [InlineData(0.5, 1, 200, 100)]
    [InlineData(50.1, 100.2, 200, 100)]
    [InlineData(500, 1000, 200, 100)]
    [InlineData(75000, 220000, 225, 75)]
    [InlineData(75000, 220000, 0, 75)]
    public void TimelineRangeConvertsInBothDirections(double value, double maximum, double duration, double seconds)
    {
        Assert.Equal(seconds, PlayerTimelineBridgeMath.ConvertRangeToSeconds(value, 0, maximum, duration)!.Value, 8);
        Assert.Equal(value, PlayerTimelineBridgeMath.ConvertSecondsToRangeValue(seconds, 0, maximum, duration)!.Value, 8);
        Assert.Equal(0, PlayerTimelineBridgeMath.ConvertSecondsToRangeValue(-20, 0, maximum, duration));
        Assert.Equal(maximum, PlayerTimelineBridgeMath.ConvertSecondsToRangeValue(6000, 0, maximum, duration));
    }

    [Theory]
    [InlineData(10, 1, 225, 225)]
    [InlineData(0, 0, 0, 225)]
    [InlineData(10, 0, double.PositiveInfinity, 225)]
    [InlineData(10, 0, 105, 0)]
    [InlineData(0.5, 0, 1, 0)]
    [InlineData(50, 0, 100, 0)]
    [InlineData(10, 0, 600, 225)]
    [InlineData(10000, 0, 15000, 0)]
    [InlineData(10000, 0, 400000, 225)]
    public void TimelineRangeRejectsUnsupportedBounds(double value, double minimum, double maximum, double duration)
    {
        Assert.Null(PlayerTimelineBridgeMath.ConvertRangeToSeconds(value, minimum, maximum, duration));
        Assert.Null(PlayerTimelineBridgeMath.ConvertSecondsToRangeValue(10, minimum, maximum, duration));
    }

    [Fact]
    public void TimelineRangeRejectsInvalidValues()
    {
        Assert.Null(PlayerTimelineBridgeMath.ConvertRangeToSeconds(-1, 0, 225, 225));
        Assert.Null(PlayerTimelineBridgeMath.ConvertRangeToSeconds(226, 0, 225, 225));
        Assert.Null(PlayerTimelineBridgeMath.ConvertRangeToSeconds(double.NaN, 0, 225, 225));
        Assert.Null(PlayerTimelineBridgeMath.ConvertSecondsToRangeValue(double.PositiveInfinity, 0, 225, 225));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void ExternalTimelinePromotesLocalClockAndFollowsPlayerSeeks(bool alreadyPlaying)
    {
        var clock = new PlaybackClockTracker();
        UpdateWithoutTimeline(clock, 0, alreadyPlaying ? "Playing" : "Paused");
        var sampledAt = Now.AddSeconds(2);
        Assert.True(clock.UpdateFromExternalTimeline(Identity, true, 7, 225, sampledAt));
        Assert.Equal(ProgressMode.RealSmtc, clock.Mode);
        Assert.Equal(7, clock.CurrentPosition(sampledAt));

        sampledAt = sampledAt.AddSeconds(1);
        Assert.True(clock.UpdateFromExternalTimeline(Identity, true, 8.5, 225, sampledAt));
        Assert.Equal(8, clock.CurrentPosition(sampledAt));
        Assert.True(clock.UpdateFromExternalTimeline(Identity, true, 120, 225, sampledAt));
        Assert.Equal(120, clock.CurrentPosition(sampledAt));
        Assert.Equal(225, clock.CurrentPosition(sampledAt.AddMinutes(3)));
        Assert.True(clock.UpdateFromExternalTimeline(Identity, true, 10, 225, sampledAt.AddSeconds(1)));
        Assert.Equal(10, clock.CurrentPosition(sampledAt.AddSeconds(1)));
    }

    [Fact]
    public void ExternalTimelineCalibratesAtThresholdAndPreservesPauseResume()
    {
        var clock = new PlaybackClockTracker();
        Assert.True(clock.UpdateFromExternalTimeline(Identity, false, 0, 225, Now));
        Assert.True(clock.UpdateFromExternalTimeline(Identity, false, 0.8, 225, Now));
        Assert.Equal(0.8, clock.CurrentPosition(Now));

        Assert.True(clock.UpdateFromExternalTimeline(Identity, true, 0.8, 225, Now.AddSeconds(4)));
        Assert.Equal(2.8, clock.CurrentPosition(Now.AddSeconds(6)));
        Assert.True(clock.UpdateFromExternalTimeline(Identity, false, 2.5, 225, Now.AddSeconds(6)));
        Assert.Equal(2.8, clock.CurrentPosition(Now.AddSeconds(10)));
    }

    [Fact]
    public void ExternalTimelineOnAnotherTrackResetsPreviousPlaybackRateAndSmtcEvidence()
    {
        var clock = new PlaybackClockTracker();
        clock.UpdateFromSmtc(Identity, true, 50, 225, 0, Now, 2, null, Now, "Playing");
        var next = Identity with { Title = "七里香" };
        Assert.True(clock.UpdateFromExternalTimeline(next, true, 2, 200, Now.AddSeconds(1)));
        Assert.Equal(next, clock.TrackIdentity);
        Assert.Equal(3, clock.CurrentPosition(Now.AddSeconds(2)));

        clock.UpdateFromSmtc(next, true, 5, 200, 0, Now.AddSeconds(-1), 1, null, Now.AddSeconds(2), "Playing");
        Assert.Equal(8, clock.CurrentPosition(Now.AddSeconds(2)));
    }

    [Theory]
    [InlineData(double.NaN, 225)]
    [InlineData(double.PositiveInfinity, 225)]
    [InlineData(0, double.PositiveInfinity)]
    [InlineData(0, double.NaN)]
    [InlineData(-1, 225)]
    [InlineData(0, 15)]
    [InlineData(226.1, 225)]
    public void ExternalTimelineRejectsInvalidSamplesWithoutChangingClock(double position, double duration)
    {
        var clock = new PlaybackClockTracker();
        Assert.True(clock.UpdateFromExternalTimeline(Identity, true, 40, 225, Now));
        Assert.False(clock.UpdateFromExternalTimeline(Identity with { Title = "Other" }, false, position, duration, Now));
        Assert.False(clock.UpdateFromExternalTimeline(null, false, 1, 225, Now));
        Assert.Equal(Identity, clock.TrackIdentity);
        Assert.Equal(41, clock.CurrentPosition(Now.AddSeconds(1)));
    }

    [Theory]
    [InlineData(ProgressMode.Unknown, false, false, false)]
    [InlineData(ProgressMode.Unknown, true, false, false)]
    [InlineData(ProgressMode.Unknown, false, true, true)]
    [InlineData(ProgressMode.EstimatedLocal, false, false, false)]
    [InlineData(ProgressMode.EstimatedLocal, true, false, false)]
    [InlineData(ProgressMode.EstimatedLocal, false, true, true)]
    [InlineData(ProgressMode.RealSmtc, false, false, false)]
    [InlineData(ProgressMode.RealSmtc, true, false, true)]
    [InlineData(ProgressMode.RealSmtc, false, true, true)]
    public void SeekRequiresAControllablePlayerTimeline(ProgressMode mode, bool smtc, bool bridge, bool expected) =>
        Assert.Equal(expected, PlaybackClockTracker.CanControlPlayerSeek(mode, smtc, bridge));

    [Fact]
    public void MidTrackStartupCompensatesForSmtcDelayAndUsesRelativePosition()
    {
        var clock = new PlaybackClockTracker();
        clock.UpdateFromSmtc(Identity, true, 55, 225, 10, Now.AddSeconds(-3), 1.5, null, Now, "Playing");

        Assert.Equal(ProgressMode.RealSmtc, clock.Mode);
        Assert.Equal(49.5, clock.CurrentPosition(Now));
        Assert.Equal(52.5, clock.CurrentPosition(Now.AddSeconds(2)));
        Assert.Equal(215, clock.CurrentPosition(Now.AddMinutes(10)));
    }

    [Theory]
    [InlineData(null)]
    [InlineData(0.0)]
    [InlineData(-1.0)]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(4.1)]
    public void InvalidPlayingRateAdvancesAtNormalSpeed(double? rate)
    {
        var clock = new PlaybackClockTracker();
        clock.UpdateFromSmtc(Identity, true, 30, 215, 0, Now, rate, null, Now, "Playing");

        Assert.Equal(32, clock.CurrentPosition(Now.AddSeconds(2)));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(3)]
    [InlineData(-43201)]
    public void InvalidSmtcTimestampAnchorsAtReceipt(int offset)
    {
        var clock = new PlaybackClockTracker();
        var timestamp = offset == 0 ? default : Now.AddSeconds(offset);
        clock.UpdateFromSmtc(Identity, true, 30, 215, 0, timestamp, 1, null, Now, "Playing");

        Assert.Equal(30, clock.CurrentPosition(Now));
        Assert.Equal(32, clock.CurrentPosition(Now.AddSeconds(2)));
    }

    [Fact]
    public void DuplicateAndOutOfOrderSamplesPreserveCalibratedClockAndApplyRateChanges()
    {
        var clock = new PlaybackClockTracker();
        clock.UpdateFromSmtc(Identity, true, 30, 215, 0, Now, 1, null, Now, "Playing");
        clock.CalibrateTo(50, Now.AddSeconds(2));
        clock.UpdateFromSmtc(Identity, true, 30, 215, 0, Now, 2, null, Now.AddSeconds(3), "Playing");
        clock.UpdateFromSmtc(Identity, true, 20, 215, 0, Now.AddSeconds(-1), 2, null, Now.AddSeconds(4), "Playing");

        Assert.Equal(55, clock.CurrentPosition(Now.AddSeconds(5)));

        clock.UpdateFromSmtc(Identity, true, 15, 215, 0, Now.AddSeconds(5), 1, null, Now.AddSeconds(5), "Playing");
        Assert.Equal(15, clock.CurrentPosition(Now.AddSeconds(5)));
    }

    [Fact]
    public void MissingTimelineCanPauseResumeAndCalibrateBeforeResettingForNextTrack()
    {
        var clock = new PlaybackClockTracker();
        UpdateWithoutTimeline(clock, 0, "Paused");
        Assert.Equal(ProgressMode.Unknown, clock.Mode);

        UpdateWithoutTimeline(clock, 1);
        Assert.Equal(ProgressMode.EstimatedLocal, clock.Mode);
        Assert.Equal(0, clock.CurrentPosition(Now.AddSeconds(1)));
        Assert.Equal(4, clock.CurrentPosition(Now.AddSeconds(5)));

        UpdateWithoutTimeline(clock, 5, "Paused");
        Assert.Equal(4, clock.CurrentPosition(Now.AddSeconds(8)));
        UpdateWithoutTimeline(clock, 8);
        Assert.Equal(6, clock.CurrentPosition(Now.AddSeconds(10)));

        clock.CalibrateTo(68, Now.AddSeconds(10));
        Assert.Equal(70, clock.CurrentPosition(Now.AddSeconds(12)));
        Assert.Equal(69, clock.CurrentPosition(Now.AddSeconds(12), 69));

        clock.UpdateFromSmtc(Identity with { Title = "七里香" }, true, 0, 0, 0, default, null, null, Now.AddSeconds(12), "Playing");
        Assert.Equal(0, clock.CurrentPosition(Now.AddSeconds(12)));
        Assert.Equal(2, clock.CurrentPosition(Now.AddSeconds(14)));
    }

    [Fact]
    public void LocalCalibrationAlignsMidTrackStartupAndUsesEstimatedDuration()
    {
        var clock = new PlaybackClockTracker();
        clock.UpdateFromSmtc(Identity, true, 0, 0, 0, default, null, 215, Now, "Playing");
        clock.CalibrateTo(200, Now.AddSeconds(3));

        Assert.Equal(207, clock.CurrentPosition(Now.AddSeconds(10)));
        Assert.Equal(215, clock.CurrentPosition(Now.AddSeconds(30)));
    }

    [Theory]
    [InlineData("Paused")]
    [InlineData("Changing")]
    public void RealClockFreezesAtTransitionAndResumesWithoutReplayingDuplicateSample(string status)
    {
        var clock = new PlaybackClockTracker();
        clock.UpdateFromSmtc(Identity, true, 20, 215, 0, Now, 1, null, Now, "Playing");
        clock.UpdateFromSmtc(Identity, false, 20, 215, 0, Now.AddSeconds(3), 0, null, Now.AddSeconds(3), status);
        Assert.Equal(23, clock.CurrentPosition(Now.AddSeconds(7)));

        clock.UpdateFromSmtc(Identity, true, 20, 215, 0, Now.AddSeconds(3), null, null, Now.AddSeconds(7), "Playing");
        Assert.Equal(25, clock.CurrentPosition(Now.AddSeconds(9)));
    }

    [Fact]
    public void SamePlayerRestartResetsEstimatedPositionAndAcceptsEarlierSmtcSamples()
    {
        var clock = new PlaybackClockTracker();
        UpdateWithoutTimeline(clock, 0);
        UpdateWithoutTimeline(clock, 8, "Stopped");
        Assert.Equal(8, clock.CurrentPosition(Now.AddSeconds(9)));
        UpdateWithoutTimeline(clock, 10, "Changing");
        UpdateWithoutTimeline(clock, 11);
        Assert.Equal(0, clock.CurrentPosition(Now.AddSeconds(11)));

        clock.UpdateFromSmtc(Identity, true, 45, 215, 0, Now.AddSeconds(12), 1, null, Now.AddSeconds(12), "Playing");
        clock.UpdateFromSmtc(Identity, false, 45, 215, 0, Now.AddSeconds(13), 1, null, Now.AddSeconds(13), "Stopped");
        clock.UpdateFromSmtc(Identity, true, 0, 215, 0, Now.AddSeconds(11), 1, null, Now.AddSeconds(14), "Playing");
        Assert.Equal(3, clock.CurrentPosition(Now.AddSeconds(14)));
    }

    [Fact]
    public void UnknownDurationQueryRunsOnceAndUpgradesWhenDurationArrives()
    {
        var gate = new TrackLookupGate();
        Assert.Equal((true, true), gate.Evaluate(Identity, Song));
        gate.Start(Song);
        Assert.Equal((false, false), gate.Evaluate(Identity, Song));

        var upgraded = Song with { Duration = 215 };
        Assert.Equal((false, true), gate.Evaluate(Identity, upgraded));
        gate.Start(upgraded);
        Assert.Equal((false, false), gate.Evaluate(Identity, upgraded));
    }

    [Theory]
    [InlineData(null, false)]
    [InlineData("track-1", true)]
    public void UnknownDurationWithoutArtistRequiresNativeId(string? nativeId, bool expected)
    {
        var gate = new TrackLookupGate();
        var track = Song with { Artist = "", NativeId = nativeId };
        Assert.Equal((true, expected), gate.Evaluate(Identity with { Artist = "" }, track));
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void LateAlbumUpgradesMissOrUnboundResult(bool hadWinner)
    {
        var gate = new TrackLookupGate();
        gate.Evaluate(Identity, Song);
        var lookup = gate.Start(Song);
        LyricsCandidate? winner = hadWinner ? new("QQ", "qq", "track-1", Song.Title, Song.Artist, "叶惠美", 215, new([])) : null;
        Assert.True(gate.TryComplete(lookup, winner));

        var upgraded = Song with { Album = "叶惠美" };
        Assert.Equal((false, true), gate.Evaluate(Identity, upgraded));
        gate.Start(upgraded);
        Assert.Equal((false, false), gate.Evaluate(Identity, upgraded));
    }

    [Fact]
    public void OldLookupCannotWriteAfterSameSongSwitchesPlayersOrClears()
    {
        var gate = new TrackLookupGate();
        gate.Evaluate(Identity, Song);
        var oldLookup = gate.Start(Song);

        Assert.Equal((true, true), gate.Evaluate(Identity with { AppId = "CloudMusic.exe" }, Song));
        var newLookup = gate.Start(Song);
        Assert.False(gate.TryComplete(oldLookup, null));
        gate.Cancel(oldLookup);
        Assert.Equal((false, false), gate.Evaluate(Identity with { AppId = "CloudMusic.exe" }, Song));
        Assert.True(gate.TryComplete(newLookup, null));

        Assert.Equal((true, false), gate.Evaluate(null, null));
        Assert.Equal((true, true), gate.Evaluate(Identity, Song));
    }

    [Fact]
    public void SameTrackUpgradeSupersedesTheEarlierInFlightLookup()
    {
        var gate = new TrackLookupGate();
        gate.Evaluate(Identity, Song);
        var oldLookup = gate.Start(Song);
        var upgraded = Song with { Duration = 215, Album = "叶惠美" };
        Assert.Equal((false, true), gate.Evaluate(Identity, upgraded));
        var newLookup = gate.Start(upgraded);

        Assert.False(gate.TryComplete(oldLookup, null));
        gate.Cancel(oldLookup);
        Assert.True(gate.TryComplete(newLookup, null));
    }

    [Fact]
    public void DiagnosticsSnapshotAndRecordingIncludeAllFieldsAndEvents()
    {
        var snapshot = CreateDiagnosticsSnapshot();
        var recorder = new DiagnosticsRecorder();
        recorder.StartRecording(Now);
        recorder.RecordEvent("clock", "calibrated", Now.AddSeconds(1));
        recorder.RecordEvent("source access_token=kind-private", "retry password=event-private", Now.AddSeconds(2));

        var stopTime = Now.AddSeconds(3);
        var snapshotText = DiagnosticsRecorder.FormatSnapshot(snapshot, stopTime);
        var report = recorder.StopAndFormat(snapshot, stopTime);

        string[] expectedSnapshotLines =
        [
            "CapturedAtUtc: 2026-12-09T00:00:03.0000000+00:00",
            "AppVersion: 1.2.3-test",
            "OsDescription: Windows",
            "ProcessArchitecture: X64",
            "PlayerLabel: QQ Music",
            "PlayerVersion: 20.1",
            "SourceAppUserModelId: QQMusic.exe",
            "PlaybackStatus: Playing",
            "RawPlaybackRate: 1.5",
            "EffectiveRate: 1.5",
            "RawStartTimeSeconds: 10",
            "RawEndTimeSeconds: 225",
            "RawPositionSeconds: 55",
            "LastUpdatedTimeUtc: 2026-12-08T23:59:57.0000000+00:00",
            "RawTitle: 晴天 (原版) [redacted]",
            "RawArtist: 周杰伦 (原始艺人)",
            "RawAlbum: 叶惠美 (原始专辑)",
            "CleanTitle: 晴天",
            "CleanArtist: 周杰伦",
            "CleanAlbum: 叶惠美",
            "Platform: qq",
            "ComputedPositionSeconds: 49.5",
            "EffectiveDurationSeconds: 215",
            "ProgressMode: RealSmtc",
            "DurationSource: PlayerReported",
            "WinnerProvider: QQ",
            "WinnerId: track-1",
            "WinnerTitle: 晴天",
            "WinnerArtist: 周杰伦",
            "WinnerAlbum: 叶惠美",
            "WinnerDuration: 215",
            "SelectionReason: exact match",
            "EstimatedDuration: 214.5",
            "Sources: 2",
            "  Provider: QQ",
            "  Status: matched",
            "  HasCandidate: True",
            "  ElapsedMs: 12.5",
            "  Provider: Fallback",
            "  Status: rejected",
            "  HasCandidate: False",
            "  ElapsedMs: 34",
            "  Error: request failed at [redacted]",
            "  RejectReason: duration mismatch"
        ];

        var actualLines = snapshotText.Split(Environment.NewLine, StringSplitOptions.None);
        foreach (var line in expectedSnapshotLines)
            Assert.Contains(line, actualLines);

        Assert.StartsWith(snapshotText, report);
        Assert.Contains("StartedAtUtc: 2026-12-09T00:00:00.0000000+00:00", report);
        Assert.Contains("StoppedAtUtc: 2026-12-09T00:00:03.0000000+00:00", report);
        Assert.Contains("Events: 2", report);
        Assert.Contains("2026-12-09T00:00:01.0000000+00:00 clock: calibrated", report);
        Assert.Contains("2026-12-09T00:00:02.0000000+00:00 source [redacted]: retry [redacted]", report);
        Assert.DoesNotContain("title-private", report);
        Assert.DoesNotContain("source-private.example", report);
        Assert.DoesNotContain("kind-private", report);
        Assert.DoesNotContain("event-private", report);
    }

    [Fact]
    public void DiagnosticsSanitizeStripsCredentialsAndEmailsAndUrls()
    {
        const string input = """
            track 晴天 contact listener+test@example.com
            ACCESS_TOKEN=access-private&status=ready refresh_token='refresh private value'
            {"client_secret":"client \"private\" value","password":"password private value","secret":"generic private value"}
            Cookie: session=cookie-private; other=other-cookie-private
            Authorization: Bearer auth-private
            links http://plain.example/song https://secure.example/song file:///C:/private/song.lrc
            """;

        var sanitized = DiagnosticsRecorder.Sanitize(input);

        Assert.Contains("track 晴天 contact", sanitized);
        Assert.Contains("status=ready", sanitized);
        Assert.Contains("[redacted]", sanitized);
        string[] removed =
        [
            "ACCESS_TOKEN", "refresh_token", "client_secret", "password", "\"secret\"",
            "Cookie:", "Authorization:", "listener+test@example.com", "access-private",
            "refresh private value", "client", "password private value", "generic private value",
            "cookie-private", "other-cookie-private", "auth-private", "http://", "https://",
            "file://", "plain.example", "secure.example", "song.lrc"
        ];
        foreach (var value in removed)
            Assert.DoesNotContain(value, sanitized);

        Assert.Equal("晴天 — 周杰伦", DiagnosticsRecorder.Sanitize("晴天 — 周杰伦"));
        Assert.Equal(string.Empty, DiagnosticsRecorder.Sanitize(null));
    }

    [Fact]
    public void DiagnosticsRecordingExpiresAndStopsCleanly()
    {
        var recorder = new DiagnosticsRecorder();
        var snapshot = CreateDiagnosticsSnapshot();
        Assert.False(recorder.IsRecording);
        Assert.False(recorder.IsExpired(Now));
        Assert.Equal(0, recorder.RemainingSeconds(Now));
        recorder.RecordEvent("ignored", "before-start", Now);

        recorder.StartRecording(Now);
        Assert.True(recorder.IsRecording);
        Assert.Equal(30, recorder.RemainingSeconds(Now));
        Assert.Equal(1, recorder.RemainingSeconds(Now.AddMilliseconds(29_999)));
        Assert.False(recorder.IsExpired(Now.AddMilliseconds(29_999)));
        for (var index = 0; index < 300; index++)
            recorder.RecordEvent("sample", $"sample-{index:D3}", Now.AddSeconds(1));

        recorder.RecordEvent("ignored", "over-capacity", Now.AddSeconds(2));
        var expiry = Now.AddSeconds(30);
        Assert.True(recorder.IsExpired(expiry));
        Assert.Equal(0, recorder.RemainingSeconds(expiry));

        var report = recorder.StopAndFormat(snapshot, expiry);
        Assert.Contains("Events: 300", report);
        Assert.Contains("sample-000", report);
        Assert.Contains("sample-299", report);
        Assert.DoesNotContain("before-start", report);
        Assert.DoesNotContain("over-capacity", report);
        Assert.False(recorder.IsRecording);
        Assert.False(recorder.IsExpired(expiry));
        Assert.Equal(0, recorder.RemainingSeconds(expiry));

        recorder.StartRecording(expiry, TimeSpan.FromSeconds(2));
        Assert.Equal(2, recorder.RemainingSeconds(expiry));
        recorder.RecordEvent("sample", "new-recording", expiry.AddSeconds(1));
        var secondExpiry = expiry.AddSeconds(2);
        Assert.True(recorder.IsExpired(secondExpiry));
        recorder.RecordEvent("ignored", "at-expiry", secondExpiry);

        var restartedReport = recorder.StopAndFormat(snapshot, secondExpiry);
        Assert.Contains("Events: 1", restartedReport);
        Assert.Contains("new-recording", restartedReport);
        Assert.DoesNotContain("sample-000", restartedReport);
        Assert.DoesNotContain("at-expiry", restartedReport);
        Assert.Equal(
            DiagnosticsRecorder.FormatSnapshot(snapshot, secondExpiry),
            recorder.StopAndFormat(snapshot, secondExpiry));
    }

    [Fact]
    public void BuildProfileIsolatesTestVersionDataDirectory()
    {
        var root = Path.Combine(Path.GetTempPath(), "NotchMuseProfileTests");
        var release = BuildProfile.IsTestVersion("1.2.3+build-with-hyphen");
        var prerelease = BuildProfile.IsTestVersion("1.2.3-preview.1+build");
        var overridden = BuildProfile.IsTestVersion("1.2.3", "test");

        Assert.False(release);
        Assert.False(BuildProfile.IsTestVersion("1.2.3", " \t "));
        Assert.False(BuildProfile.IsTestVersion(null));
        Assert.True(prerelease);
        Assert.True(overridden);
        Assert.True(BuildProfile.IsTestVersion(null, "test"));
        Assert.Equal(Path.Combine(root, "NotchMuse"), BuildProfile.ResolveDataDirectory(root, release));
        Assert.Equal(Path.Combine(root, "NotchMuse-Test"), BuildProfile.ResolveDataDirectory(root, prerelease));
        Assert.Equal(Path.Combine(root, "NotchMuse-Test"), BuildProfile.ResolveDataDirectory(root, overridden));
    }

    private static DiagnosticsSnapshot CreateDiagnosticsSnapshot() =>
        new(
            AppVersion: "1.2.3-test",
            OsDescription: "Windows",
            ProcessArchitecture: "X64",
            PlayerLabel: "QQ Music",
            PlayerVersion: "20.1",
            SourceAppUserModelId: "QQMusic.exe",
            PlaybackStatus: "Playing",
            RawPlaybackRate: 1.5,
            EffectiveRate: 1.5,
            RawStartTimeSeconds: 10,
            RawEndTimeSeconds: 225,
            RawPositionSeconds: 55,
            LastUpdatedTimeUtc: Now.AddSeconds(-3),
            RawTitle: "晴天 (原版) title-private@example.com",
            RawArtist: "周杰伦 (原始艺人)",
            RawAlbum: "叶惠美 (原始专辑)",
            CleanTitle: "晴天",
            CleanArtist: "周杰伦",
            CleanAlbum: "叶惠美",
            Platform: "qq",
            ComputedPositionSeconds: 49.5,
            EffectiveDurationSeconds: 215,
            ProgressMode: ProgressMode.RealSmtc,
            DurationSource: DurationSource.PlayerReported,
            WinnerProvider: "QQ",
            WinnerId: "track-1",
            WinnerTitle: "晴天",
            WinnerArtist: "周杰伦",
            WinnerAlbum: "叶惠美",
            WinnerDuration: 215,
            SelectionReason: "exact match",
            EstimatedDuration: 214.5,
            Sources:
            [
                new("QQ", "matched", true, 12.5, null, null),
                new("Fallback", "rejected", false, 34, "request failed at https://source-private.example/lyrics", "duration mismatch")
            ]);

    [Fact]
    public void SeekVerifiesMovedRelativePositionWithinToleranceWithUnchangedTimestamp()
    {
        var tracker = new SeekVerificationTracker();
        var generation = tracker.Begin(60, 20, Now, Now);

        var result = tracker.EvaluateSmtcSample(
            generation, Identity, Identity, 67.5, 10, Now, Now.AddMilliseconds(200));

        Assert.Equal(new SeekVerificationResult(SeekOutcome.PlayerVerified, 60, 57.5), result);
        Assert.False(tracker.HasPending);
        Assert.Equal(generation, tracker.Generation);
    }

    [Theory]
    [InlineData(60.0)]
    [InlineData(22.0)]
    public void SeekIsIgnoredAtTimeoutWhenSmtcKeepsReportingTheOldPosition(double target)
    {
        var tracker = new SeekVerificationTracker();
        var generation = tracker.Begin(target, 20, Now, Now);

        Assert.Null(tracker.EvaluateSmtcSample(
            generation, Identity, Identity, 30, 10, Now, Now.AddMilliseconds(1399)));
        Assert.True(tracker.HasPending);

        var result = tracker.EvaluateSmtcSample(
            generation, Identity, Identity, 30, 10, Now, Now.AddMilliseconds(1400));

        Assert.Equal(new SeekVerificationResult(SeekOutcome.PlayerIgnored, target, 20), result);
        Assert.False(tracker.HasPending);
    }

    [Fact]
    public void SeekTimeoutUsesLastObservedPositionWhenNoNewSampleArrives()
    {
        var tracker = new SeekVerificationTracker();
        tracker.Begin(60, 20, Now, Now);

        Assert.Null(tracker.CheckTimeout(Now.AddMilliseconds(1399), 20));
        Assert.True(tracker.HasPending);

        var result = tracker.CheckTimeout(Now.AddMilliseconds(1400), 20);

        Assert.Equal(new SeekVerificationResult(SeekOutcome.PlayerIgnored, 60, 20), result);
        Assert.False(tracker.HasPending);
        Assert.Null(tracker.CheckTimeout(Now.AddSeconds(2), 20));
    }

    [Fact]
    public void TrackSwitchCancelsPendingSeekAndInvalidatesItsGeneration()
    {
        var tracker = new SeekVerificationTracker();
        var generation = tracker.Begin(60, 20, Now, Now);
        var nextTrack = Identity with { Title = "七里香" };

        var result = tracker.EvaluateSmtcSample(
            generation, nextTrack, Identity, 9, 10, Now, Now.AddMilliseconds(100));

        Assert.Equal(new SeekVerificationResult(SeekOutcome.PlayerIgnored, 60, -1), result);
        Assert.False(tracker.HasPending);
        Assert.Equal(generation + 1, tracker.Generation);
        Assert.Null(tracker.EvaluateSmtcSample(
            generation, Identity, Identity, 70, 10, Now, Now.AddMilliseconds(200)));
    }

    [Fact]
    public void OlderGenerationCannotCompleteOrCancelNewerSeek()
    {
        var tracker = new SeekVerificationTracker();
        var firstGeneration = tracker.Begin(60, 20, Now, Now);
        var secondGeneration = tracker.Begin(90, 20, Now, Now.AddMilliseconds(100));
        var nextTrack = Identity with { Title = "七里香" };
        var sampledAt = Now.AddMilliseconds(200);

        Assert.Equal(firstGeneration + 1, secondGeneration);
        Assert.Null(tracker.EvaluateSmtcSample(
            firstGeneration, Identity, Identity, 100, 10, sampledAt, sampledAt));
        Assert.Null(tracker.EvaluateSmtcSample(
            firstGeneration, Identity, nextTrack, 100, 10, sampledAt, sampledAt));
        Assert.True(tracker.HasPending);
        Assert.Equal(secondGeneration, tracker.Generation);

        var result = tracker.EvaluateSmtcSample(
            secondGeneration, Identity, Identity, 100, 10, sampledAt, sampledAt);

        Assert.Equal(new SeekVerificationResult(SeekOutcome.PlayerVerified, 90, 90), result);
        Assert.False(tracker.HasPending);
    }

    [Fact]
    public void UnknownDurationNetEaseLyricsUseTitleDerivedAlbumStem()
    {
        var track = new Track("破茧 (running to the top)", "ONE YANG", "破茧", 0, Platform: "netease");

        var candidate = new LyricsCandidate(
            "NetEase",
            "netease",
            "3343666266",
            "破茧 (running to the top)",
            "ONE YANG",
            "破茧（钢琴版）",
            154.5,
            new(Enumerable.Range(0, 15)
                .Select(i => new LyricLine(i * 10, $"Vocal phrase {i}"))
                .ToArray()),
            MatcherScore: 85);

        var decision = LyricsSelection.Select([candidate], track);

        Assert.Equal("3343666266", decision.Winner?.Id);
        Assert.Equal("selected", decision.Reason);
        Assert.Equal(154.5, decision.EstimatedDuration);
        Assert.Equal(DurationSource.EstimatedFromLyrics, decision.DurationSource);
    }

    private static void UpdateWithoutTimeline(PlaybackClockTracker clock, int seconds, string status = "Playing") =>
        clock.UpdateFromSmtc(Identity, status == "Playing", 0, 0, 0, default, null, null, Now.AddSeconds(seconds), status);
}
