using System.ComponentModel;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.RegularExpressions;
using System.Windows.Automation;

namespace NotchMuse.Platform;

public sealed class DesktopProgressUiaProbe : IDisposable
{
    private const string TimePattern = @"\d{1,4}:[0-5]\d";
    private static readonly Regex Combined = new($@"^\s*({TimePattern})\s*[/|]\s*({TimePattern})\s*$");
    private static readonly Regex Single = new($@"^\s*{TimePattern}\s*$");
    private static readonly PropertyCondition TextControls = new(AutomationElement.ControlTypeProperty, ControlType.Text);

    private sealed record Target(string TrackKey, nint Handle, string ProcessName, long SetAt);
    private readonly object gate = new();
    private readonly Thread thread;
    private Target? target;
    private bool disposed;
    private (int Current, int Total)? progress;
    private long advancedAt;
    private string status = "idle";

    public DesktopProgressUiaProbe()
    {
        thread = new Thread(Poll) { IsBackground = true, Name = "NotchMuse desktop progress UIA" };
        thread.SetApartmentState(ApartmentState.STA);
        thread.Start();
    }

    public void SetTarget(string? trackKey, nint windowHandle, string processName)
    {
        lock (gate)
        {
            if (disposed || (target?.TrackKey == trackKey && (target?.Handle ?? 0) == windowHandle))
                return;
            target = trackKey is null || windowHandle == 0 ? null
                : new Target(trackKey, windowHandle, processName, Environment.TickCount64);
            progress = null;
            advancedAt = long.MinValue;
            status = target is null ? "idle" : "track grace";
        }
    }

    public bool TryGetProgress(out int currentSec, out int totalSec, out bool isAdvancing)
    {
        lock (gate)
        {
            currentSec = progress?.Current ?? -1;
            totalSec = progress?.Total ?? 0;
            isAdvancing = progress is not null && advancedAt != long.MinValue &&
                Environment.TickCount64 - advancedAt <= 1500;
            return progress is not null;
        }
    }

    public string DescribeStatus()
    {
        lock (gate)
            return target is null ? status : $"{target.ProcessName} {status}";
    }

    private void Poll()
    {
        Target? lastTarget = null;
        long lastScan = Environment.TickCount64 - 2000;
        AutomationElement? currentControl = null;
        AutomationElement? totalControl = null;
        while (true)
        {
            Target? selected;
            lock (gate)
            {
                if (disposed) return;
                selected = target;
            }
            if (selected != lastTarget)
            {
                lastTarget = selected;
                currentControl = totalControl = null;
            }

            var now = Environment.TickCount64;
            if (selected is not null && now - selected.SetAt >= 1200)
            {
                (int Current, int Total)? reading = null;
                var detail = "no progress controls";
                try
                {
                    if (currentControl is not null)
                        reading = Read(currentControl.Current.Name, totalControl?.Current.Name);
                    if (reading is null && now - lastScan >= 2000)
                    {
                        lastScan = now;
                        (currentControl, totalControl, reading) = Scan(selected.Handle);
                    }
                }
                catch (Exception error) when (error is ExternalException or Win32Exception or
                    InvalidOperationException or ArgumentException or UnauthorizedAccessException or NotSupportedException)
                {
                    currentControl = totalControl = null;
                    detail = error.GetType().Name;
                }

                lock (gate)
                {
                    if (ReferenceEquals(target, selected))
                    {
                        if (reading is { } sample && progress is { } old && sample.Total == old.Total &&
                            sample.Current > old.Current && sample.Current - old.Current <= 3)
                            advancedAt = now;
                        else if (reading is null || progress is { } previous && previous != reading)
                            advancedAt = long.MinValue;
                        progress = reading;
                        status = reading is { } time ? $"{time.Current}/{time.Total}s" : detail;
                    }
                }
            }

            lock (gate)
            {
                if (disposed) return;
                Monitor.Wait(gate, 400);
            }
        }
    }

    private static (AutomationElement? Current, AutomationElement? Total, (int, int)? Reading) Scan(nint handle)
    {
        var root = AutomationElement.FromHandle(handle);
        var controls = root.FindAll(TreeScope.Descendants, TextControls).Cast<AutomationElement>();
        var times = new List<(AutomationElement Control, string Text)>();
        foreach (var control in controls)
        {
            var text = control.Current.Name;
            if (Read(text, null) is { } combined) return (control, null, combined);
            if (Single.IsMatch(text)) times.Add((control, text));
        }

        for (var i = 0; i + 1 < times.Count; i++)
            if (Read(times[i].Text, times[i + 1].Text) is { } split)
                return (times[i].Control, times[i + 1].Control, split);
        return default;
    }

    private static (int Current, int Total)? Read(string first, string? second)
    {
        if (second is null)
        {
            var match = Combined.Match(first);
            if (!match.Success) return null;
            first = match.Groups[1].Value;
            second = match.Groups[2].Value;
        }
        else if (!Single.IsMatch(first) || !Single.IsMatch(second))
            return null;

        var current = ParseSeconds(first);
        var total = ParseSeconds(second);
        return total >= 15 && current <= total + 2 ? (current, total) : null;
    }

    private static int ParseSeconds(string text)
    {
        var colon = text.IndexOf(':');
        return 60 * int.Parse(text.AsSpan(0, colon), CultureInfo.InvariantCulture) +
            int.Parse(text.AsSpan(colon + 1), CultureInfo.InvariantCulture);
    }

    public void Dispose()
    {
        lock (gate)
        {
            disposed = true;
            target = null;
            progress = null;
            status = "disposed";
            Monitor.Pulse(gate);
        }
    }
}
