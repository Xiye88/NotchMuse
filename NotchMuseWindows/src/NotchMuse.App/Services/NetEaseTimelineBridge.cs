using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Windows.Automation;
using NotchMuse.Core;

namespace NotchMuse.App.Services;

public sealed record NetEaseTimelineSample(double PositionSeconds, double DurationSeconds, bool CanSeek, string Source);

public sealed class NetEaseTimelineBridge
{
    private const int MaxWindows = 3;
    private const int MaxNodes = 160;
    private const int MaxDepth = 10;
    private const int FailureLimit = 5;
    private readonly object probeLock = new();
    private readonly UiaEmptyProbeBackoff emptyProbeBackoff = new();
    private int consecutiveFailures;
    private long cooldownUntil;
    private (IntPtr Window, int[] RuntimeId)? lastSeekTarget;

    public string LastProbeSummary { get; private set; } = "unprobed";

    public NetEaseTimelineSample? TryReadTimeline(
        double knownDurationSeconds, CancellationToken cancellationToken = default)
    {
        lock (probeLock)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                var probe = Probe(knownDurationSeconds, cancellationToken);
                LastProbeSummary = probe.Summary;
                lastSeekTarget = probe.Range is { SeekRuntimeId: { } id } range && probe.Sample?.CanSeek == true
                    ? (range.Window, id)
                    : null;
                return probe.Sample;
            }
            catch (Win32Exception)
            {
                lastSeekTarget = null;
                LastProbeSummary = "win=unavailable";
                return null;
            }
        }
    }

    public bool TrySeek(double targetSeconds, double durationSeconds, CancellationToken cancellationToken = default)
    {
        lock (probeLock)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (IsCoolingDown || !double.IsFinite(durationSeconds) || durationSeconds <= 15)
                return false;

            try
            {
                var probe = Probe(durationSeconds, cancellationToken);
                if (probe is not { Sample.CanSeek: true, Range: { SeekRuntimeId: { } id } range } ||
                    (lastSeekTarget is { } previous &&
                        (range.Window != previous.Window || !id.AsSpan().SequenceEqual(previous.RuntimeId))) ||
                    PlayerTimelineBridgeMath.ConvertSecondsToRangeValue(
                        targetSeconds, range.Minimum, range.Maximum, probe.Sample.DurationSeconds) is not double value)
                {
                    return false;
                }

                cancellationToken.ThrowIfCancellationRequested();
                return TryAutomation(() =>
                {
                    range.Pattern.SetValue(value);
                    return true;
                }, out _);
            }
            catch (Win32Exception)
            {
                return false;
            }
        }
    }

    private (NetEaseTimelineSample? Sample, TimelineRange? Range, string Summary) Probe(
        double knownDuration, CancellationToken cancellationToken)
    {
        var pids = new HashSet<uint>();
        foreach (var process in Process.GetProcessesByName("cloudmusic"))
        {
            using (process) pids.Add((uint)process.Id);
        }

        cancellationToken.ThrowIfCancellationRequested();
        if (emptyProbeBackoff.ShouldSkipProbe(pids, Stopwatch.GetElapsedTime(0)))
            return (null, null, "backoff_no_uia");
        if (IsCoolingDown)
            return (null, null, "cooldown");

        var windows = FindWindows(pids, cancellationToken);
        var probe = ProbeWindows(windows, knownDuration, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
        return emptyProbeBackoff.RecordProbe(windows.Count > 0, probe.Sample is not null, Stopwatch.GetElapsedTime(0))
            ? (null, null, "backoff_no_uia")
            : probe;
    }

    private (NetEaseTimelineSample? Sample, TimelineRange? Range, string Summary) ProbeWindows(
        List<(IntPtr Handle, double BottomRegion, int Width)> windows,
        double knownDuration, CancellationToken cancellationToken)
    {
        var summary = $"win={windows.Count}";
        foreach (var window in windows)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (!TryAutomation(() => AutomationElement.FromHandle(window.Handle), out var root) || root is null)
                continue;

            var texts = new List<string>();
            var ranges = new List<TimelineRange>();
            var walker = TreeWalker.RawViewWalker;
            var visited = 0;
            Visit(root, 0);
            cancellationToken.ThrowIfCancellationRequested();

            var textTimeline = PlayerTimelineBridgeMath.ExtractTimelineFromTexts(texts, knownDuration);
            var plausibleRanges = new List<(TimelineRange Range, double Position, double Duration)>();
            foreach (var range in ranges)
            {
                var duration = textTimeline?.DurationSeconds ?? knownDuration;
                if (duration <= 15)
                {
                    duration = PlayerTimelineBridgeMath.ConvertRangeToSeconds(
                        range.Maximum, range.Minimum, range.Maximum, 0) ?? 0;
                }

                if (!double.IsFinite(duration) || duration is <= 15 or > 7200 ||
                    PlayerTimelineBridgeMath.ConvertRangeToSeconds(
                        range.Value, range.Minimum, range.Maximum, duration) is not double position ||
                    position > duration + 1 ||
                    (textTimeline is { } measured && Math.Abs(position - measured.PositionSeconds) > 2))
                {
                    continue;
                }

                var rangeDuration = PlayerTimelineBridgeMath.ConvertRangeToSeconds(
                    range.Maximum, range.Minimum, range.Maximum, duration);
                if (textTimeline is null && rangeDuration is > 15 and <= 7200)
                    duration = rangeDuration.Value;

                plausibleRanges.Add((range, position, duration));
            }

            var selected = plausibleRanges.Count == 1 ? plausibleRanges[0] : default;
            if (textTimeline.HasValue && plausibleRanges.Count > 1)
            {
                var writable = plausibleRanges.Where(candidate => candidate.Range.SeekRuntimeId is not null).ToArray();
                if (writable.Length == 1) selected = writable[0];
            }

            var canSeek = selected.Range?.SeekRuntimeId is not null && !IsCoolingDown;
            var slider = canSeek ? "rw" : ranges.Count > 0 ? "ro" : "none";
            summary = $"win={windows.Count} text={(textTimeline.HasValue ? "ok" : "none")} slider={slider}";

            if (!IsCoolingDown && textTimeline is { DurationSeconds: > 15 } time)
            {
                var position = selected.Range is not null && selected.Position <= time.DurationSeconds + 1
                    ? selected.Position : time.PositionSeconds;
                return (new(position, time.DurationSeconds, canSeek, "uia_text"), selected.Range, summary);
            }

            if (!IsCoolingDown && selected.Range is not null)
                return (new(selected.Position, selected.Duration, canSeek, "uia_range"), selected.Range, summary);

            void Visit(AutomationElement element, int depth)
            {
                visited++;
                Collect(element);
                if (depth >= MaxDepth || !CanVisit() ||
                    !TryAutomation(() => walker.GetFirstChild(element), out var child))
                {
                    return;
                }

                while (child is not null && CanVisit())
                {
                    var current = child;
                    Visit(current, depth + 1);
                    if (!CanVisit() || !TryAutomation(() => walker.GetNextSibling(current), out child))
                        break;
                }
            }

            bool CanVisit() => visited < MaxNodes && !IsCoolingDown && !cancellationToken.IsCancellationRequested;

            void Collect(AutomationElement element)
            {
                if (!TryAutomation(() => element.Current.ControlType, out var type) ||
                    (type != ControlType.Text && type != ControlType.Edit &&
                        type != ControlType.Slider && type != ControlType.ProgressBar) ||
                    !TryAutomation(() => !element.Current.IsOffscreen, out var visible) || !visible)
                {
                    return;
                }

                if (!TryAutomation(() => element.Current.Name, out var name)) return;
                if (type == ControlType.Text || type == ControlType.Edit)
                {
                    if (type == ControlType.Edit && !IsClockText(name) &&
                        TryAutomation(() => element.TryGetCurrentPattern(ValuePattern.Pattern, out var pattern)
                            ? ((ValuePattern)pattern).Current.Value
                            : null, out var value))
                    {
                        name = value;
                    }

                    if (IsClockText(name)) texts.Add(name!);
                    return;
                }

                if (!TryAutomation(() => element.Current.AutomationId, out var automationId) ||
                    IsVolume(name) || IsVolume(automationId) ||
                    !TryAutomation(() => element.Current.BoundingRectangle, out var bounds) ||
                    bounds.IsEmpty || bounds.Width <= 0 || bounds.Height <= 0 || bounds.Top < window.BottomRegion ||
                    !TryAutomation(() => element.TryGetCurrentPattern(RangeValuePattern.Pattern, out var pattern)
                        ? pattern as RangeValuePattern
                        : null, out var rangePattern) ||
                    rangePattern is null)
                {
                    return;
                }

                if (TryAutomation(() =>
                    {
                        var range = rangePattern.Current;
                        var writable = type == ControlType.Slider && !range.IsReadOnly && element.Current.IsEnabled;
                        return (range.Value, range.Minimum, range.Maximum, Writable: writable);
                    }, out var timelineRange))
                {
                    // Short or vertical sliders can be volume or other ancillary controls.
                    if (bounds.Width < Math.Max(80, window.Width * 0.15) || bounds.Width <= bounds.Height)
                        return;

                    int[]? runtimeId = null;
                    if (timelineRange.Writable &&
                        TryAutomation(() => element.GetRuntimeId(), out var id) && id is { Length: > 0 })
                    {
                        runtimeId = id;
                    }
                    ranges.Add(new(rangePattern, timelineRange.Value, timelineRange.Minimum, timelineRange.Maximum,
                        window.Handle, runtimeId));
                }
            }
        }

        return (null, null, summary);

        static bool IsClockText(string? text) => text is { Length: <= 24 } && text.IndexOfAny([':', '：']) >= 0;
        static bool IsVolume(string? label) => label?.Contains("volume", StringComparison.OrdinalIgnoreCase) == true ||
            label?.Contains("音量", StringComparison.Ordinal) == true;
    }

    private static List<(IntPtr Handle, double BottomRegion, int Width)> FindWindows(
        HashSet<uint> pids, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var windows = new List<(IntPtr, double, int)>(MaxWindows);
        if (pids.Count == 0) return windows;

        _ = EnumWindows((window, _) =>
        {
            if (cancellationToken.IsCancellationRequested) return false;
            GetWindowThreadProcessId(window, out var pid);
            if (pids.Contains(pid) && IsWindowVisible(window) && GetWindowRect(window, out var rect) &&
                rect.Bottom - rect.Top >= 240 && rect.Right - rect.Left >= 360)
            {
                windows.Add((window, rect.Top + (rect.Bottom - rect.Top) * 0.55, rect.Right - rect.Left));
            }

            return windows.Count < MaxWindows;
        }, IntPtr.Zero);
        cancellationToken.ThrowIfCancellationRequested();
        return windows;
    }

    private bool IsCoolingDown => Stopwatch.GetTimestamp() < cooldownUntil;

    private bool TryAutomation<T>(Func<T> operation, out T value)
    {
        value = default!;
        if (IsCoolingDown) return false;

        try
        {
            value = operation();
            consecutiveFailures = 0;
            return true;
        }
        catch (Exception ex) when (ex is COMException or ElementNotAvailableException
            or ElementNotEnabledException or InvalidOperationException or TimeoutException)
        {
            if (++consecutiveFailures >= FailureLimit)
            {
                consecutiveFailures = 0;
                cooldownUntil = Stopwatch.GetTimestamp() + 15 * Stopwatch.Frequency;
            }
            return false;
        }
    }

    private sealed record TimelineRange(
        RangeValuePattern Pattern, double Value, double Minimum, double Maximum, IntPtr Window, int[]? SeekRuntimeId);

    [return: MarshalAs(UnmanagedType.Bool)]
    private delegate bool EnumWindowCallback(IntPtr window, IntPtr state);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumWindows(EnumWindowCallback callback, IntPtr state);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsWindowVisible(IntPtr window);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetWindowRect(IntPtr window, out NativeRect rect);

    [StructLayout(LayoutKind.Sequential)]
    private readonly record struct NativeRect(int Left, int Top, int Right, int Bottom);
}
