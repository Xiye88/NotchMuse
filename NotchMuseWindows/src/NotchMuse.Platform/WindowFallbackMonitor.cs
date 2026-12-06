using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using NotchMuse.Core;

namespace NotchMuse.Platform;

public sealed record DesktopWindowObservation(
    string ProcessName,
    int ProcessId,
    string WindowClass,
    string WindowTitle,
    string Platform,
    string Title,
    string Artist,
    bool IsPlaying,
    double Position);

public sealed record DesktopFallbackSnapshot(
    string Platform,
    string Title,
    string Artist,
    bool IsPlaying,
    double Position,
    int ProcessId,
    string ProcessName,
    string WindowClass,
    string WindowTitle,
    DateTimeOffset CapturedAt,
    double Duration = 0,
    bool HasRealTimeline = false);

public sealed class WasapiAudioSessionProbe
{
    private static readonly Guid MmDeviceEnumeratorClsid = new("BCDE0395-E52F-467C-8E3D-C4579291692E");
    private static readonly Guid AudioSessionManager2Iid = new("77AA99A0-1BD6-484F-8B70-2C239C295283");

    public HashSet<int> GetActiveAudioProcessIds()
    {
        var result = new HashSet<int>();

        IMMDeviceEnumerator? enumerator = null;
        IMMDeviceCollection? devices = null;
        try
        {
            var enumeratorType = Type.GetTypeFromCLSID(MmDeviceEnumeratorClsid);
            if (enumeratorType is null) return result;

            enumerator = Activator.CreateInstance(enumeratorType) as IMMDeviceEnumerator;
            if (enumerator is null) return result;

            if (enumerator.EnumAudioEndpoints(EDataFlow.Render, 1, out devices) == 0 &&
                devices is not null && devices.GetCount(out var count) == 0 && count > 0)
            {
                for (uint index = 0; index < count; index++)
                {
                    IMMDevice? device = null;
                    try
                    {
                        if (devices.Item(index, out device) == 0 && device is not null)
                            ReadAudioSessions(device, result);
                    }
                    catch (Exception ex) when (IsAudioProbeFailure(ex)) { }
                    finally { ReleaseComObject(device); }
                }
            }
            else
            {
                IMMDevice? device = null;
                try
                {
                    if (enumerator.GetDefaultAudioEndpoint(EDataFlow.Render, ERole.Multimedia, out device) == 0 &&
                        device is not null)
                        ReadAudioSessions(device, result);
                }
                finally { ReleaseComObject(device); }
            }
        }
        catch (Exception ex) when (IsAudioProbeFailure(ex)) { }
        finally
        {
            ReleaseComObject(devices);
            ReleaseComObject(enumerator);
        }

        return result;
    }

    private static void ReadAudioSessions(IMMDevice device, HashSet<int> result)
    {
        object? managerObject = null;
        IAudioSessionEnumerator? sessions = null;
        try
        {
            var sessionManagerIid = AudioSessionManager2Iid;
            if (device.Activate(in sessionManagerIid, CLSCTX.InprocServer, IntPtr.Zero, out managerObject) != 0 ||
                managerObject is not IAudioSessionManager2 manager ||
                manager.GetSessionEnumerator(out sessions) != 0 || sessions is null ||
                sessions.GetCount(out var count) != 0)
                return;

            for (var index = 0; index < count; index++)
            {
                IAudioSessionControl? control = null;
                try
                {
                    if (sessions.GetSession(index, out control) != 0 || control is not IAudioSessionControl2 control2 ||
                        control.GetState(out var state) != 0 || state != AudioSessionState.Active ||
                        control2.GetProcessId(out var processId) != 0 || processId is 0 or > int.MaxValue)
                        continue;

                    if (control is IAudioMeterInformation meter &&
                        meter.GetPeakValue(out var peak) == 0 && peak <= 0.00001f)
                        continue;

                    result.Add((int)processId);
                }
                catch (Exception ex) when (IsAudioProbeFailure(ex)) { }
                finally { ReleaseComObject(control); }
            }
        }
        finally
        {
            ReleaseComObject(sessions);
            ReleaseComObject(managerObject);
        }
    }

    private static bool IsAudioProbeFailure(Exception ex) =>
        ex is COMException or InvalidOperationException or NotSupportedException or UnauthorizedAccessException;

    private static void ReleaseComObject(object? value)
    {
        if (value is null || !Marshal.IsComObject(value))
            return;

        try
        {
            Marshal.ReleaseComObject(value);
        }
        catch (COMException)
        {
        }
    }

    private enum EDataFlow
    {
        Render = 0,
        Capture = 1,
        All = 2
    }

    private enum ERole
    {
        Console = 0,
        Multimedia = 1,
        Communications = 2
    }

    private enum AudioSessionState
    {
        Inactive = 0,
        Active = 1,
        Expired = 2
    }

    private enum CLSCTX
    {
        InprocServer = 0x1
    }

    [ComImport]
    [Guid("A95664D2-9614-4F35-A746-DE8DB63617E6")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDeviceEnumerator
    {
        [PreserveSig]
        int EnumAudioEndpoints(EDataFlow dataFlow, uint stateMask, out IMMDeviceCollection? devices);

        [PreserveSig]
        int GetDefaultAudioEndpoint(EDataFlow dataFlow, ERole role, out IMMDevice? device);

        [PreserveSig]
        int GetDevice([MarshalAs(UnmanagedType.LPWStr)] string id, out IMMDevice? device);

        [PreserveSig]
        int RegisterEndpointNotificationCallback(IntPtr client);

        [PreserveSig]
        int UnregisterEndpointNotificationCallback(IntPtr client);
    }

    [ComImport]
    [Guid("0BD7A1BE-7A1A-44DB-8397-C0AEBCA11B99")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDeviceCollection
    {
        [PreserveSig]
        int GetCount(out uint count);

        [PreserveSig]
        int Item(uint index, out IMMDevice? device);
    }

    [ComImport]
    [Guid("D666063F-1587-4E43-81F1-B948E807363F")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IMMDevice
    {
        [PreserveSig]
        int Activate(
            in Guid iid,
            CLSCTX classContext,
            IntPtr activationParameters,
            [MarshalAs(UnmanagedType.Interface)] out object? activatedInterface);

        [PreserveSig]
        int OpenPropertyStore(uint access, out object? propertyStore);

        [PreserveSig]
        int GetId([MarshalAs(UnmanagedType.LPWStr)] out string? id);

        [PreserveSig]
        int GetState(out uint state);
    }

    [ComImport]
    [Guid("77AA99A0-1BD6-484F-8B70-2C239C295283")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioSessionManager2
    {
        [PreserveSig]
        int GetAudioSessionControl(in Guid audioSessionGuid, uint streamFlags, out object? sessionControl);

        [PreserveSig]
        int GetSimpleAudioVolume(in Guid audioSessionGuid, uint streamFlags, out object? audioVolume);

        [PreserveSig]
        int GetSessionEnumerator(out IAudioSessionEnumerator? sessionEnumerator);

        [PreserveSig]
        int RegisterSessionNotification(IntPtr client);

        [PreserveSig]
        int UnregisterSessionNotification(IntPtr client);

        [PreserveSig]
        int RegisterDuckNotification([MarshalAs(UnmanagedType.LPWStr)] string sessionId, IntPtr client);

        [PreserveSig]
        int UnregisterDuckNotification(IntPtr client);
    }

    [ComImport]
    [Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioSessionEnumerator
    {
        [PreserveSig]
        int GetCount(out int count);

        [PreserveSig]
        int GetSession(int sessionIndex, out IAudioSessionControl? sessionControl);
    }

    [ComImport]
    [Guid("F4B1A599-7266-4319-A8CA-E70ACB11E8CD")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioSessionControl
    {
        [PreserveSig]
        int GetState(out AudioSessionState state);

        [PreserveSig]
        int GetDisplayName([MarshalAs(UnmanagedType.LPWStr)] out string? displayName);

        [PreserveSig]
        int SetDisplayName([MarshalAs(UnmanagedType.LPWStr)] string displayName, in Guid eventContext);

        [PreserveSig]
        int GetIconPath([MarshalAs(UnmanagedType.LPWStr)] out string? iconPath);

        [PreserveSig]
        int SetIconPath([MarshalAs(UnmanagedType.LPWStr)] string iconPath, in Guid eventContext);

        [PreserveSig]
        int GetGroupingParam(out Guid groupingParam);

        [PreserveSig]
        int SetGroupingParam(in Guid groupingParam, in Guid eventContext);

        [PreserveSig]
        int RegisterAudioSessionNotification(IntPtr client);

        [PreserveSig]
        int UnregisterAudioSessionNotification(IntPtr client);
    }

    [ComImport]
    [Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioSessionControl2
    {
        [PreserveSig]
        int GetState(out AudioSessionState state);

        [PreserveSig]
        int GetDisplayName([MarshalAs(UnmanagedType.LPWStr)] out string? displayName);

        [PreserveSig]
        int SetDisplayName([MarshalAs(UnmanagedType.LPWStr)] string displayName, in Guid eventContext);

        [PreserveSig]
        int GetIconPath([MarshalAs(UnmanagedType.LPWStr)] out string? iconPath);

        [PreserveSig]
        int SetIconPath([MarshalAs(UnmanagedType.LPWStr)] string iconPath, in Guid eventContext);

        [PreserveSig]
        int GetGroupingParam(out Guid groupingParam);

        [PreserveSig]
        int SetGroupingParam(in Guid groupingParam, in Guid eventContext);

        [PreserveSig]
        int RegisterAudioSessionNotification(IntPtr client);

        [PreserveSig]
        int UnregisterAudioSessionNotification(IntPtr client);

        [PreserveSig]
        int GetSessionIdentifier([MarshalAs(UnmanagedType.LPWStr)] out string? sessionIdentifier);

        [PreserveSig]
        int GetSessionInstanceIdentifier([MarshalAs(UnmanagedType.LPWStr)] out string? sessionInstanceIdentifier);

        [PreserveSig]
        int GetProcessId(out uint processId);

        [PreserveSig]
        int IsSystemSoundsSession();

        [PreserveSig]
        int SetDuckingPreference([MarshalAs(UnmanagedType.Bool)] bool optOut);
    }

    [ComImport]
    [Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064")]
    [InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioMeterInformation
    {
        [PreserveSig]
        int GetPeakValue(out float peak);

        [PreserveSig]
        int GetMeteringChannelCount(out int channelCount);

        [PreserveSig]
        int GetChannelsPeakValues(int channelCount, [Out] float[] peakValues);

        [PreserveSig]
        int QueryHardwareSupport(out uint hardwareSupportMask);

        [PreserveSig]
        int GetChannelPeakValue(int channelNumber, out float peak);
    }
}

public sealed class DesktopWindowFallbackProbe : IDisposable
{
    private static readonly string[] TargetProcesses = ["cloudmusic", "KuGou", "QQMusic", "kwmusic"];
    private readonly WasapiAudioSessionProbe audioProbe = new();
    private readonly DesktopProgressUiaProbe uiaProbe = new();
    private readonly object probeLock = new();
    private readonly Dictionary<string, DateTimeOffset> silenceSince = new(StringComparer.OrdinalIgnoreCase);
    private readonly List<DesktopWindowObservation> observations = [];
    private DesktopFallbackSnapshot? previous;
    private bool localSeekOverride;
    private bool disposed;
    private string lastActiveAudioApps = "";

    public DesktopFallbackSnapshot? Probe(string selection)
    {
        var audioProcesses = audioProbe.GetActiveAudioProcessIds();
        var targetsByPid = new Dictionary<int, string>();
        foreach (var process in Process.GetProcesses())
        {
            try
            {
                var processName = process.ProcessName;
                if (TargetProcess(processName) is { } targetName)
                    targetsByPid[process.Id] = targetName;
            }
            catch (Exception ex) when (ex is InvalidOperationException or NotSupportedException)
            {
            }
            finally
            {
                process.Dispose();
            }
        }

        var activeAudioProcessNames = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        foreach (var processId in audioProcesses)
        {
            if (targetsByPid.TryGetValue(processId, out var targetProcessName))
            {
                activeAudioProcessNames.Add(targetProcessName);
                continue;
            }

            Process? process = null;
            try
            {
                process = Process.GetProcessById(processId);
                if (TargetProcess(process.ProcessName) is { } targetName)
                    activeAudioProcessNames.Add(targetName);
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or NotSupportedException or UnauthorizedAccessException)
            {
            }
            finally
            {
                process?.Dispose();
            }
        }

        bool IsAudioActive(int pid, string processName) =>
            audioProcesses.Contains(pid) || activeAudioProcessNames.Contains(processName);

        var candidates = new List<(nint Window, int ProcessId, string ProcessName, string ClassName, string Title, bool IsVisible, ParsedDesktopTrack Track)>();
        if (targetsByPid.Count > 0)
        {
            EnumWindows((window, lParam) =>
            {
                try
                {
                    _ = GetWindowThreadProcessId(window, out var ownerPid);
                    var pid = checked((int)ownerPid);
                    if (!targetsByPid.TryGetValue(pid, out var processName))
                        return true;

                    var title = ReadWindowText(window);
                    if (title.Trim().Length == 0)
                        return true;

                    var className = ReadWindowClass(window);
                    if (processName.Equals("cloudmusic", StringComparison.OrdinalIgnoreCase) &&
                        !className.Equals("OrpheusBrowserHost", StringComparison.OrdinalIgnoreCase))
                        return true;

                    var parsed = DesktopWindowTitleParser.TryParse(processName, title);
                    if (parsed is not null)
                        candidates.Add((window, pid, processName, className, title, IsWindowVisible(window), parsed));
                }
                catch (Exception ex) when (ex is InvalidOperationException or OverflowException)
                {
                }
                return true;
            }, IntPtr.Zero);
        }

        lock (probeLock)
        {
            if (disposed) return null;
            lastActiveAudioApps = string.Join(",", activeAudioProcessNames.OrderBy(name => name));
            observations.Clear();
            var selected = candidates
                .Where(candidate => MatchesSelection(candidate.Track.Platform, selection))
                .OrderByDescending(candidate => IsAudioActive(candidate.ProcessId, candidate.ProcessName))
                .ThenByDescending(candidate => candidate.IsVisible)
                .ThenBy(candidate => candidate.ProcessName, StringComparer.OrdinalIgnoreCase)
                .FirstOrDefault();

            if (selected.Track is null)
            {
                previous = null;
                localSeekOverride = false;
                uiaProbe.SetTarget(null, 0, "");
                silenceSince.Clear();
                return null;
            }

            var identity = $"{selected.Track.Platform}|{selected.Track.Title}|{selected.Track.Artist}";
            var sameTrack = SameTrack(previous, selected.Track);
            if (!sameTrack)
            {
                localSeekOverride = false;
                silenceSince.Clear();
            }

            uiaProbe.SetTarget(identity, selected.Window, selected.ProcessName);
            var hasTimeline = uiaProbe.TryGetProgress(out var currentSec, out var totalSec, out var uiaAdvancing) &&
                currentSec >= 0 && totalSec > 0;
            var duration = hasTimeline ? totalSec : 0;
            var isPlaying = IsAudioActive(selected.ProcessId, selected.ProcessName) || uiaAdvancing;
            var now = DateTimeOffset.UtcNow;

            if (isPlaying || hasTimeline)
                silenceSince.Remove(identity);
            else
            {
                if (silenceSince.TryAdd(identity, now) ||
                    (now - silenceSince[identity]).TotalSeconds < 1.8)
                    isPlaying = sameTrack && previous!.IsPlaying;
            }

            var position = sameTrack ? previous!.Position : 0;
            if (hasTimeline && !localSeekOverride)
                position = currentSec;
            else if (sameTrack && previous!.IsPlaying)
                position += Math.Max(0, (now - previous.CapturedAt).TotalSeconds);
            if (hasTimeline) position = Math.Min(position, duration);

            observations.Add(new DesktopWindowObservation(
                selected.ProcessName,
                selected.ProcessId,
                selected.ClassName,
                selected.Title,
                selected.Track.Platform,
                selected.Track.Title,
                selected.Track.Artist,
                isPlaying,
                position));

            var snapshot = new DesktopFallbackSnapshot(
                selected.Track.Platform,
                selected.Track.Title,
                selected.Track.Artist,
                isPlaying,
                position,
                selected.ProcessId,
                selected.ProcessName,
                selected.ClassName,
                selected.Title,
                now,
                duration,
                hasTimeline);

            previous = snapshot;
            return snapshot;
        }
    }

    public IReadOnlyList<string> DescribeCurrentState()
    {
        lock (probeLock)
        {
            if (observations.Count == 0)
                return [$"Desktop fallback observations: none ActiveAudioApps={lastActiveAudioApps} UiaProgress={uiaProbe.DescribeStatus()}"];

            return observations.Select(observation =>
                $"DesktopFallback App={observation.ProcessName} PID={observation.ProcessId} " +
                $"Class={observation.WindowClass} WindowTitle={observation.WindowTitle} " +
                $"Platform={observation.Platform} Title={observation.Title} Artist={observation.Artist} " +
                $"Playing={observation.IsPlaying} Position={observation.Position:F2}s " +
                $"ActiveAudioApps={lastActiveAudioApps} UiaProgress={uiaProbe.DescribeStatus()}").ToArray();
        }
    }

    public void ApplyLocalSeek(double seconds)
    {
        lock (probeLock)
        {
            if (previous is null || !double.IsFinite(seconds)) return;
            localSeekOverride = true;
            previous = previous with
            {
                Position = previous.Duration > 0 ? Math.Clamp(seconds, 0, previous.Duration) : Math.Max(0, seconds),
                CapturedAt = DateTimeOffset.UtcNow
            };
        }
    }

    public void Dispose()
    {
        lock (probeLock)
        {
            disposed = true;
            previous = null;
            uiaProbe.Dispose();
        }
    }

    private static string? TargetProcess(string processName) =>
        TargetProcesses.FirstOrDefault(name => processName.StartsWith(name, StringComparison.OrdinalIgnoreCase));

    private static bool MatchesSelection(string platform, string selection) =>
        selection.Equals("all", StringComparison.OrdinalIgnoreCase) ||
        selection.Equals("auto", StringComparison.OrdinalIgnoreCase) ||
        platform.Equals(selection, StringComparison.OrdinalIgnoreCase);

    private static bool SameTrack(DesktopFallbackSnapshot? snapshot, ParsedDesktopTrack track) =>
        snapshot is not null &&
        snapshot.Platform.Equals(track.Platform, StringComparison.OrdinalIgnoreCase) &&
        snapshot.Title.Equals(track.Title, StringComparison.Ordinal) &&
        snapshot.Artist.Equals(track.Artist, StringComparison.Ordinal);

    private static string ReadWindowText(IntPtr window)
    {
        var buffer = new StringBuilder(512);
        _ = GetWindowText(window, buffer, buffer.Capacity);
        return buffer.ToString();
    }

    private static string ReadWindowClass(IntPtr window)
    {
        var buffer = new StringBuilder(256);
        _ = GetClassName(window, buffer, buffer.Capacity);
        return buffer.ToString().Trim();
    }

    private delegate bool EnumWindowsProc(IntPtr window, IntPtr parameter);

    [DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumWindows(EnumWindowsProc callback, IntPtr parameter);

    [DllImport("user32.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsWindowVisible(IntPtr window);

    [DllImport("user32.dll", ExactSpelling = true)]
    private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern int GetWindowText(IntPtr window, StringBuilder text, int maxCount);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    private static extern int GetClassName(IntPtr window, StringBuilder className, int maxCount);
}
