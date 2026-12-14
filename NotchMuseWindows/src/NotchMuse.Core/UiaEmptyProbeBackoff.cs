namespace NotchMuse.Core;

public sealed class UiaEmptyProbeBackoff
{
    private const int EmptyProbeLimit = 3;
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(60);
    private HashSet<uint> processIds = [];
    private int consecutiveEmptyProbes;
    private TimeSpan? retryAt;

    public bool ShouldSkipProbe(HashSet<uint> currentProcessIds, TimeSpan now)
    {
        if (!processIds.SetEquals(currentProcessIds))
        {
            processIds = new HashSet<uint>(currentProcessIds);
            consecutiveEmptyProbes = 0;
            retryAt = null;
        }

        return retryAt is { } deadline && now < deadline;
    }

    public bool RecordProbe(bool hasVisibleWindows, bool hasSample, TimeSpan now)
    {
        if (!hasVisibleWindows || hasSample)
        {
            consecutiveEmptyProbes = 0;
            retryAt = null;
            return false;
        }

        // After the initial streak, allow one retry per interval while probes stay empty.
        if (retryAt is null && ++consecutiveEmptyProbes < EmptyProbeLimit)
            return false;

        consecutiveEmptyProbes = 0;
        retryAt = now + RetryDelay;
        return true;
    }
}
