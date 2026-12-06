namespace NotchMuse.Core;

public sealed class PlaybackTimelineTracker
{
    private string? trackKey;

    public double AnchorPosition { get; private set; }
    public DateTimeOffset AnchorAt { get; private set; }
    public double LastRawPosition { get; private set; }
    public DateTimeOffset LastRawUpdatedAt { get; private set; }
    public DateTimeOffset TrackObservedAt { get; private set; }
    public double Rate { get; private set; } = 1.0;
    public bool IsPlaying { get; private set; }
    public bool IsFrozenTimeline { get; private set; }
    public bool HasLocalClockOverride { get; private set; }
    public string TimelineMode => HasLocalClockOverride ? "smtc_local_override"
        : IsFrozenTimeline ? "smtc_frozen_est" : "smtc_live";

    public static double SanitizeRate(double? rawRate) =>
        rawRate is > 0.25 and <= 4.0 ? rawRate.Value : 1.0;

    public double CurrentPosition(DateTimeOffset now, double duration) =>
        ClampPosition(AnchorPosition + (IsPlaying ? Math.Max(0, (now - AnchorAt).TotalSeconds) * Rate : 0), duration);

    public void ObserveSmtc(string trackKey, bool isPlaying, double rawPosition, double duration,
        double? rawRate, DateTimeOffset lastUpdatedTime, DateTimeOffset now)
    {
        var rawPos = ClampPosition(rawPosition, duration);
        var rate = SanitizeRate(rawRate);
        var age = (now - lastUpdatedTime).TotalSeconds;
        var validLastUpdated = lastUpdatedTime > DateTimeOffset.UnixEpoch && age >= -5 &&
            age <= Math.Max(duration > 0 ? duration + 60 : 0, 7200);
        var reportedPos = ClampPosition(rawPos + (isPlaying && validLastUpdated ? Math.Max(0, age) * rate : 0), duration);

        if (!string.Equals(this.trackKey, trackKey, StringComparison.Ordinal))
        {
            this.trackKey = trackKey;
            AnchorPosition = reportedPos;
            TrackObservedAt = now;
            IsFrozenTimeline = false;
            HasLocalClockOverride = false;
        }
        else
        {
            var localPos = CurrentPosition(now, duration);
            var rawMoved = Math.Abs(rawPos - LastRawPosition) > 0.25;
            var duplicate = !rawMoved && (lastUpdatedTime == LastRawUpdatedAt ||
                rawPos <= 1.0 && localPos > 1.5 || HasLocalClockOverride);
            AnchorPosition = localPos;
            if (duplicate)
            {
                if (isPlaying && rawPos <= 1.0 && (now - TrackObservedAt).TotalSeconds >= 2.5)
                    IsFrozenTimeline = true;
            }
            else if (rawMoved)
            {
                HasLocalClockOverride = false;
                if (rawPos > 1.0) IsFrozenTimeline = false;
                if (!isPlaying || !IsPlaying || Math.Abs(reportedPos - localPos) >= 1.2)
                    AnchorPosition = reportedPos;
            }
        }

        AnchorAt = now;
        IsPlaying = isPlaying;
        Rate = rate;
        LastRawPosition = rawPos;
        LastRawUpdatedAt = lastUpdatedTime;
    }

    public void ApplyUserSeek(double targetSeconds, double duration, DateTimeOffset now, bool keepLocalOverride)
    {
        AnchorPosition = ClampPosition(targetSeconds, duration);
        AnchorAt = now;
        if (keepLocalOverride) HasLocalClockOverride = true;
    }

    private static double ClampPosition(double position, double duration)
    {
        if (double.IsNaN(position)) return 0;
        return double.IsFinite(duration) && duration > 0 ? Math.Clamp(position, 0, duration) : Math.Max(0, position);
    }
}
