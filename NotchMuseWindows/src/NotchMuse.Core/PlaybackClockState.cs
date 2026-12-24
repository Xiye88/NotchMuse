namespace NotchMuse.Core;

public readonly record struct TrackIdentity(string Title, string Artist, string AppId);

public enum ProgressMode { RealSmtc, EstimatedLocal, Unknown }

public enum SeekOutcome { Pending, PlayerVerified, PlayerIgnored, LocalCalibrationOnly }

public sealed record SeekVerificationResult(
    SeekOutcome Outcome,
    double TargetSeconds,
    double ObservedPositionSeconds);

public sealed class SeekVerificationTracker
{
    public bool HasPending { get; private set; }
    public int Generation { get; private set; }
    public double TargetSeconds { get; private set; }
    public double BaselinePositionSeconds { get; private set; }
    public DateTimeOffset RequestedAtUtc { get; private set; }
    public DateTimeOffset? BaselineSmtcUpdatedUtc { get; private set; }

    public int Begin(
        double targetSeconds,
        double baselinePositionSeconds,
        DateTimeOffset? baselineSmtcUpdatedUtc,
        DateTimeOffset nowUtc)
    {
        Generation++;
        HasPending = true;
        TargetSeconds = targetSeconds;
        BaselinePositionSeconds = baselinePositionSeconds;
        RequestedAtUtc = nowUtc;
        BaselineSmtcUpdatedUtc = baselineSmtcUpdatedUtc;
        return Generation;
    }

    public void Cancel()
    {
        HasPending = false;
        Generation++;
    }

    public SeekVerificationResult? EvaluateSmtcSample(
        int expectedGeneration,
        TrackIdentity? currentTrack,
        TrackIdentity? sampleTrack,
        double rawPositionSeconds,
        double rawStartTimeSeconds,
        DateTimeOffset lastUpdatedTimeUtc,
        DateTimeOffset nowUtc,
        TimeSpan? timeout = null)
    {
        if (!HasPending || expectedGeneration != Generation)
            return null;

        var relativePosition = rawPositionSeconds - rawStartTimeSeconds;
        if (currentTrack != sampleTrack)
        {
            Cancel();
            return new(SeekOutcome.PlayerIgnored, TargetSeconds, relativePosition);
        }

        var observed = Math.Max(0, relativePosition);
        var hasNewEvidence = BaselineSmtcUpdatedUtc is null ||
            lastUpdatedTimeUtc > BaselineSmtcUpdatedUtc ||
            Math.Abs(observed - BaselinePositionSeconds) >= 0.8;

        if (hasNewEvidence && Math.Abs(observed - TargetSeconds) <= 2.5)
        {
            HasPending = false;
            return new(SeekOutcome.PlayerVerified, TargetSeconds, observed);
        }

        return CheckTimeout(nowUtc, observed, timeout);
    }

    public SeekVerificationResult? CheckTimeout(
        DateTimeOffset nowUtc,
        double currentObservedSeconds,
        TimeSpan? timeout = null)
    {
        var limit = timeout ?? TimeSpan.FromMilliseconds(1400);
        if (!HasPending || nowUtc - RequestedAtUtc < limit)
            return null;

        HasPending = false;
        return new(SeekOutcome.PlayerIgnored, TargetSeconds, currentObservedSeconds);
    }
}

public sealed class PlaybackClockTracker
{
    private DateTimeOffset anchorTimeUtc;
    private double anchorPositionSeconds;
    private double effectiveRate = 1;
    private bool isPlaying;
    private bool wasStopped;
    private DateTimeOffset? lastSmtcUpdatedUtc;
    private double lastSmtcPosition;
    private double effectiveDurationSeconds;

    public TrackIdentity? TrackIdentity { get; private set; }
    public ProgressMode Mode { get; private set; } = ProgressMode.Unknown;

    public void UpdateFromSmtc(TrackIdentity? trackIdentity, bool isPlaying, double rawPositionSeconds,
        double rawEndTimeSeconds, double rawStartTimeSeconds, DateTimeOffset lastUpdatedTimeUtc,
        double? rawPlaybackRate, double? estimatedDurationSeconds, DateTimeOffset nowUtc, string playbackStatus)
    {
        var playing = isPlaying && playbackStatus is not ("Changing" or "Stopped" or "Paused");
        if (trackIdentity != TrackIdentity || (wasStopped && playing))
        {
            TrackIdentity = trackIdentity;
            Mode = ProgressMode.Unknown;
            CalibrateTo(0, nowUtc);
            lastSmtcUpdatedUtc = null;
            lastSmtcPosition = 0;
            this.isPlaying = false;
            wasStopped = false;
        }

        var rate = NormalizeRate(rawPlaybackRate);
        var freezing = this.isPlaying && !playing;
        if (this.isPlaying != playing || effectiveRate != rate)
            CalibrateTo(CurrentPosition(nowUtc, 0), nowUtc);

        var reportedDuration = rawEndTimeSeconds - rawStartTimeSeconds;
        var knownDuration = double.IsFinite(reportedDuration) && reportedDuration > 1;
        var hasSmtcTimeline = knownDuration || rawPositionSeconds > 0.05;
        effectiveDurationSeconds = knownDuration ? reportedDuration : estimatedDurationSeconds ?? 0;
        if (hasSmtcTimeline)
        {
            Mode = ProgressMode.RealSmtc;
            if (lastSmtcUpdatedUtc is null || lastUpdatedTimeUtc > lastSmtcUpdatedUtc ||
                (lastUpdatedTimeUtc == lastSmtcUpdatedUtc && rawPositionSeconds != lastSmtcPosition))
            {
                lastSmtcUpdatedUtc = lastUpdatedTimeUtc;
                lastSmtcPosition = rawPositionSeconds;
                if (!freezing)
                {
                    var age = nowUtc - lastUpdatedTimeUtc;
                    var valid = lastUpdatedTimeUtc > DateTimeOffset.MinValue.AddDays(1) &&
                        age >= TimeSpan.FromSeconds(-2) && age <= TimeSpan.FromHours(12);
                    CalibrateTo(rawPositionSeconds - rawStartTimeSeconds, valid ? lastUpdatedTimeUtc : nowUtc);
                }
            }
        }
        else if (playing || Mode == ProgressMode.EstimatedLocal)
            Mode = ProgressMode.EstimatedLocal;
        else
            Mode = ProgressMode.Unknown;

        this.isPlaying = playing;
        effectiveRate = rate;
        wasStopped = playbackStatus == "Stopped" || (wasStopped && !playing);
    }

    public bool UpdateFromExternalTimeline(TrackIdentity? trackIdentity, bool isPlaying,
        double positionSeconds, double durationSeconds, DateTimeOffset nowUtc)
    {
        if (trackIdentity is null || !double.IsFinite(positionSeconds) ||
            !double.IsFinite(durationSeconds) || durationSeconds <= 15 ||
            positionSeconds < 0 || positionSeconds > durationSeconds + 1)
        {
            return false;
        }

        if (trackIdentity != TrackIdentity)
        {
            TrackIdentity = trackIdentity;
            Mode = ProgressMode.Unknown;
            effectiveRate = 1;
            lastSmtcUpdatedUtc = null;
            lastSmtcPosition = 0;
        }

        var currentPosition = CurrentPosition(nowUtc, durationSeconds);
        if (Mode != ProgressMode.RealSmtc || Math.Abs(positionSeconds - currentPosition) >= 0.8)
            CalibrateTo(positionSeconds, nowUtc);
        else if (this.isPlaying != isPlaying)
            CalibrateTo(currentPosition, nowUtc);

        Mode = ProgressMode.RealSmtc;
        effectiveDurationSeconds = durationSeconds;
        this.isPlaying = isPlaying;
        wasStopped = false;
        return true;
    }

    public const double NetEaseEstimatedStartLeadSeconds = 1.6;

    public static double EstimatedStartupLeadSeconds(string? platform) =>
        string.Equals(platform, "netease", StringComparison.OrdinalIgnoreCase) ? NetEaseEstimatedStartLeadSeconds : 0;

    public static bool CanCalibrateLocalTimeline(ProgressMode mode, bool smtcCanSeek, bool externalBridgeCanSeek) =>
        mode == ProgressMode.EstimatedLocal && !smtcCanSeek && !externalBridgeCanSeek;

    public static bool CanControlPlayerSeek(ProgressMode mode, bool smtcCanSeek, bool externalBridgeCanSeek) =>
        (mode == ProgressMode.RealSmtc && smtcCanSeek) || externalBridgeCanSeek;

    public void CalibrateTo(double targetSeconds, DateTimeOffset nowUtc)
    {
        anchorPositionSeconds = double.IsFinite(targetSeconds) ? Math.Max(0, targetSeconds) : 0;
        anchorTimeUtc = nowUtc;
    }

    public double CurrentPosition(DateTimeOffset nowUtc, double? maxDuration = null)
    {
        var elapsed = isPlaying ? Math.Max(0, (nowUtc - anchorTimeUtc).TotalSeconds) : 0;
        var position = anchorPositionSeconds + elapsed * effectiveRate;
        var duration = maxDuration ?? effectiveDurationSeconds;
        return duration > 0 ? Math.Min(position, duration) : position;
    }

    public static double NormalizeRate(double? rawRate) =>
        rawRate is > 0 and <= 4 ? rawRate.Value : 1;
}
