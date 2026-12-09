namespace NotchMuse.Core;

public readonly record struct TrackIdentity(string Title, string Artist, string AppId);

public enum ProgressMode { RealSmtc, EstimatedLocal, Unknown }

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
