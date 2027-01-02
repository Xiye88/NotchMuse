using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Automation;
using NotchMuse.Core;
using NotchMuse.Platform;

namespace NotchMuse.App.Services;

internal enum MediaCommand { Toggle = 14, Next = 11, Previous = 12 }

internal sealed class KuGouPlaybackBridge : IDisposable
{
    private const uint INPUT_KEYBOARD = 1;
    private const uint KEYEVENTF_KEYUP = 0x0002;
    private const ushort VK_MEDIA_NEXT_TRACK = 0xB0;
    private const ushort VK_MEDIA_PREV_TRACK = 0xB1;
    private const ushort VK_MEDIA_PLAY_PAUSE = 0xB3;

    private readonly SemaphoreSlim gate = new(1);
    private readonly System.Threading.Timer timer;
    private volatile bool enabled;
    private volatile bool disposed;
    private nint window;
    private int owner;
    private AutomationElement? clock;
    private RangeValuePattern? range;
    private long nextSearch;
    private long seekCooldown;
    private long lastTitle;
    private long lastMotion;
    private long lastAudioPeak;
    private double? lastReported;
    private long lastChange;
    private DateTimeOffset lastClockChangedUtc;
    private bool writable;
    private PlaybackSnapshot? previous;
    public event Action<PlaybackSnapshot?>? Changed;

    public KuGouPlaybackBridge() => timer = new(Poll, null, Timeout.Infinite, Timeout.Infinite);

    public void Select(string selection)
    {
        enabled = selection is "auto" or "all" or "kugou";
        Schedule(0);
    }

    private void Poll(object? state)
    {
        if (!gate.Wait(0))
        {
            Schedule(500);
            return;
        }
        var delay = 500;
        try
        {
            var processes = new HashSet<int>();
            if (enabled)
            {
                foreach (var process in Process.GetProcessesByName("KuGou"))
                {
                    using (process) processes.Add(process.Id);
                }
            }
            if (processes.Count == 0) delay = 2500;
            Publish(processes.Count > 0 ? Read(processes) : null);
        }
        catch (Exception ex) when (ex is InvalidOperationException or System.ComponentModel.Win32Exception or COMException)
        {
            Publish(null);
        }
        finally
        {
            gate.Release();
            if (enabled) Schedule(delay);
        }
    }

    private void Schedule(int delay)
    {
        if (disposed) return;
        try { timer.Change(delay, Timeout.Infinite); }
        catch (ObjectDisposedException) { }
    }

    private void Publish(PlaybackSnapshot? value)
    {
        if (!enabled) value = null;
        if (value == null)
        {
            window = 0;
            owner = 0;
            ResetElements();
            if (previous == null) return;
        }
        else if (previous is { } last &&
                 value.Track.Title == last.Track.Title &&
                 value.Track.Artist == last.Track.Artist &&
                 value.Track.Duration == last.Track.Duration &&
                 value.Playing == last.Playing &&
                 value.CanSeek == last.CanSeek &&
                 (value.LastUpdatedTimeUtc == default ||
                  (value.LastUpdatedTimeUtc == last.LastUpdatedTimeUtc &&
                   value.RawPositionSeconds == last.RawPositionSeconds)))
        {
            return;
        }

        previous = value;
        if (!disposed) Changed?.Invoke(value);
    }

    private PlaybackSnapshot? Read(HashSet<int> processes)
    {
        var windows = new List<KuGouWindow>();
        var buffer = new StringBuilder(1024);
        EnumWindows((handle, _) =>
        {
            GetWindowThreadProcessId(handle, out var pid);
            if (!processes.Contains(pid)) return true;
            if (GetClassName(handle, buffer, buffer.Capacity) == 0 || buffer.ToString() != "kugou_ui") return true;
            var name = GetWindowText(handle, buffer, buffer.Capacity) > 0 ? buffer.ToString() : "";
            var visible = IsWindowVisible(handle);
            var width = 0;
            var height = 0;
            if (GetWindowRect(handle, out var rect))
            {
                width = Math.Max(0, rect.Right - rect.Left);
                height = Math.Max(0, rect.Bottom - rect.Top);
            }
            windows.Add(new(handle, visible, width, height, KuGouTitleParser.TryParse(name)));
            return true;
        }, 0);

        var tick = Environment.TickCount64;
        var titleWindow = windows.FirstOrDefault(candidate => candidate.Song is not null && candidate.Visible);
        titleWindow ??= windows.FirstOrDefault(candidate => candidate.Song is not null);
        var song = titleWindow?.Song;
        var candidates = windows
            .OrderByDescending(candidate => candidate.Visible && candidate.Width >= 300 && candidate.Height >= 200)
            .ThenByDescending(candidate => candidate.Area)
            .ToArray();
        var main = clock != null && window != 0 && candidates.Any(candidate => candidate.Handle == window)
            ? window
            : candidates.FirstOrDefault()?.Handle ?? 0;
        if (main == 0 && processes.Contains(owner)) main = window;
        if (main == 0) return null;
        GetWindowThreadProcessId(main, out var processId);
        if (!processes.Contains(processId)) return null;
        var windowChanged = window != main || owner != processId;
        if (windowChanged)
        {
            ResetElements();
            window = main;
            owner = processId;
            lastTitle = 0;
        }
        if (song != null) lastTitle = tick;
        else if (previous == null || lastTitle == 0 || tick - lastTitle > 2000) return null;

        var track = song is { } item
            ? MediaMetadataSanitizer.Clean(new(item.Title, item.Artist, "", 0, Platform: "kugou"))
            : previous!.Track;
        if (string.IsNullOrWhiteSpace(track.Title) || string.IsNullOrWhiteSpace(track.Artist)) return null;
        var sameTrack = previous is not null &&
            previous.Track.Title == track.Title && previous.Track.Artist == track.Artist;
        if (!sameTrack)
        {
            lastMotion = 0;
            lastAudioPeak = 0;
            lastReported = null;
            lastChange = 0;
            lastClockChangedUtc = default;
        }

        track = track with { Platform = "kugou" };
        var time = ReadTime(tick, candidates);
        var now = DateTimeOffset.UtcNow;
        if (time is { } sample && lastReported != sample.PositionSeconds)
        {
            if (lastReported is double old && sample.PositionSeconds > old) lastMotion = tick;
            lastReported = sample.PositionSeconds;
            lastChange = tick;
            lastClockChangedUtc = now;
        }

        if (KuGouAudio.IsActive(processes)) lastAudioPeak = tick;
        var audioPlaying = lastAudioPeak != 0 && tick - lastAudioPeak < 1500;
        var playing = (lastMotion != 0 && tick - lastMotion < 2000) || audioPlaying;

        // Hidden windows can leave a valid but frozen UIA label.
        if (playing && tick - lastChange >= 1800) time = null;
        if (time is null) lastClockChangedUtc = default;

        var position = time?.PositionSeconds ?? 0;
        var duration = time?.DurationSeconds ?? (sameTrack ? previous!.Track.Duration : 0);
        if (time == null && sameTrack)
        {
            var last = previous!;
            position = last.Position + (last.Playing ? (now - last.CapturedAt).TotalSeconds : 0);
        }
        if (duration > 0) position = Math.Min(duration, position);
        return new("kugou.exe", track with { Duration = duration }, playing, position, now, 1,
            RawEndTimeSeconds: duration, RawPositionSeconds: position,
            LastUpdatedTimeUtc: time != null ? lastClockChangedUtc : default,
            RawPlaybackStatus: playing ? "Playing" : "Paused",
            RawPlaybackRate: 1, RawTitle: track.Title, RawArtist: track.Artist,
            CanSeek: writable && tick >= seekCooldown && duration > 0);
    }

    private void ResetElements()
    {
        clock = null;
        range = null;
        writable = false;
        nextSearch = 0;
    }

    private static bool AutomationFailure(Exception e) => e is ElementNotAvailableException or
        InvalidOperationException or COMException or ArgumentException or UnauthorizedAccessException
        or ElementNotEnabledException or TimeoutException;

    private (double PositionSeconds, double DurationSeconds)? ReadTime(long tick, IReadOnlyList<KuGouWindow> candidates)
    {
        try
        {
            if (clock == null && tick >= nextSearch)
            {
                nextSearch = tick + 5000;
                foreach (var candidate in candidates.Take(3))
                {
                    if (!TryReadElements(candidate.Handle, out var candidateClock, out var candidateRange)) continue;
                    window = candidate.Handle;
                    clock = candidateClock;
                    range = candidateRange;
                    break;
                }
            }
            if (clock == null) return null;
            var result = KuGouTitleParser.TryParseTimeRatio(clock.Current.Name);
            if (result == null)
            {
                clock = null;
                writable = false;
            }
            if (range != null && result is { } ratio)
            {
                var current = range.Current;
                writable = !current.IsReadOnly && PlayerTimelineBridgeMath.ConvertSecondsToRangeValue(
                    ratio.PositionSeconds, current.Minimum, current.Maximum, ratio.DurationSeconds) != null;
            }
            return result;
        }
        catch (Exception e) when (AutomationFailure(e))
        {
            ResetElements();
            nextSearch = tick + 2500;
            return null;
        }
    }

    private static bool TryReadElements(nint handle, out AutomationElement? foundClock, out RangeValuePattern? foundRange)
    {
        foundClock = null;
        foundRange = null;
        var root = AutomationElement.FromHandle(handle);
        if (root == null) return false;
        var texts = root.FindAll(TreeScope.Descendants,
            new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Text));
        foreach (AutomationElement text in texts)
        {
            if (KuGouTitleParser.TryParseTimeRatio(text.Current.Name) == null) continue;
            foundClock = text;
            break;
        }
        if (foundClock == null) return false;
        var slider = root.FindFirst(TreeScope.Descendants, new AndCondition(
            new PropertyCondition(AutomationElement.ControlTypeProperty, ControlType.Slider),
            new PropertyCondition(AutomationElement.NameProperty, "进度")));
        if (slider != null && slider.TryGetCurrentPattern(RangeValuePattern.Pattern, out var pattern) &&
            pattern is RangeValuePattern value)
            foundRange = value;
        return true;
    }

    public bool TrySeek(double targetSeconds, double durationSeconds)
    {
        if (!gate.Wait(200)) return false;
        try
        {
            if (disposed || !enabled || !writable || range == null || Environment.TickCount64 < seekCooldown ||
                range.Current.IsReadOnly || PlayerTimelineBridgeMath.ConvertSecondsToRangeValue(targetSeconds,
                    range.Current.Minimum, range.Current.Maximum, durationSeconds) is not double value) return false;
            range.SetValue(value);
            return true;
        }
        catch (Exception e) when (AutomationFailure(e))
        {
            ResetElements();
            nextSearch = seekCooldown = Environment.TickCount64 + 5000;
            return false;
        }
        finally { gate.Release(); }
    }

    public bool SendMediaCommand(MediaCommand command)
    {
        var handle = window;
        if (!enabled || disposed || handle == 0) return false;
        GetWindowThreadProcessId(handle, out var pid);
        if (pid == 0 || pid != owner) return false;

        ushort virtualKey = command switch
        {
            MediaCommand.Toggle => VK_MEDIA_PLAY_PAUSE,
            MediaCommand.Next => VK_MEDIA_NEXT_TRACK,
            MediaCommand.Previous => VK_MEDIA_PREV_TRACK,
            _ => 0
        };
        if (virtualKey == 0) return false;

        var keyDown = new INPUT
        {
            Type = INPUT_KEYBOARD,
            Data = new InputUnion(new KEYBDINPUT
            {
                VirtualKey = virtualKey,
                ScanCode = 0,
                Flags = 0,
                Time = 0,
                ExtraInfo = 0
            })
        };
        var keyUp = keyDown;
        keyUp.Data.Keyboard.Flags = KEYEVENTF_KEYUP;

        INPUT[] inputs = [keyDown, keyUp];
        var count = (uint)inputs.Length;
        return SendInput(count, inputs, Marshal.SizeOf<INPUT>()) == count;
    }

    public void Dispose()
    {
        disposed = true;
        timer.Dispose();
    }

    private delegate bool Callback(nint handle, nint data);

    private sealed record KuGouWindow(nint Handle, bool Visible, int Width, int Height,
        (string Title, string Artist)? Song)
    {
        public long Area => (long)Width * Height;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct INPUT
    {
        public uint Type;
        public InputUnion Data;
    }

    [StructLayout(LayoutKind.Explicit)]
    private struct InputUnion
    {
        // MOUSEINPUT gives the union its native size and alignment.
        [FieldOffset(0)] public MOUSEINPUT Mouse;
        [FieldOffset(0)] public KEYBDINPUT Keyboard;

        public InputUnion(KEYBDINPUT keyboard)
        {
            Mouse = default;
            Keyboard = keyboard;
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MOUSEINPUT()
    {
        public int X = 0;
        public int Y = 0;
        public uint MouseData = 0;
        public uint Flags = 0;
        public uint Time = 0;
        public nuint ExtraInfo = 0;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct KEYBDINPUT
    {
        public ushort VirtualKey;
        public ushort ScanCode;
        public uint Flags;
        public uint Time;
        public nuint ExtraInfo;
    }

    [DllImport("user32.dll")] private static extern bool EnumWindows(Callback callback, nint data);
    [DllImport("user32.dll")] private static extern bool IsWindowVisible(nint handle);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(nint handle, out RECT rect);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint handle, out int pid);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(nint handle, StringBuilder buffer, int size);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(nint handle, StringBuilder buffer, int size);
    [DllImport("user32.dll", SetLastError = true)]
    private static extern uint SendInput(uint count, [In] INPUT[] inputs, int size);
}
