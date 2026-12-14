using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using System.Threading;
using System.Windows.Automation;
using NotchMuse.Core;

namespace NotchMuse.App.Services;

public sealed class PlayerLiveLyricReader
{
    private const int MaxWindows = 6;
    private const int MaxNodesPerWindow = 60;
    private const int MaxTaskbarTextElements = 40;
    private const int MaxTaskbarDepth = 5;
    private const int FailureLimit = 5;

    private const string PrimaryTaskbarClass = "Shell_TrayWnd";
    private const string SecondaryTaskbarClass = "Shell_SecondaryTrayWnd";

    private static readonly string[] SodaProcesses = ["qishui", "sodamusic", "luna"];
    private static readonly string[] NeteaseProcesses = ["cloudmusic"];
    private static readonly string[] QqProcesses = ["qqmusic"];
    private static readonly string[] KugouProcesses = ["kugou"];
    private static readonly string[] HostClassNames =
    [
        "Chrome_RenderWidgetHostHWND", "Chrome_WidgetWin_", "Intermediate D3D Window",
        "DesktopWindowXamlSource", "Windows.UI.Input.InputSite", "Chrome Legacy Window"
    ];

    private readonly object probeLock = new();
    private int consecutiveFailures;
    private long cooldownUntil;

    public string? TryReadCurrentLine(
        string platformId, string? trackTitle, string? trackArtist, string? playerLabel) =>
        TryReadCurrentLine(platformId, trackTitle, trackArtist, playerLabel, CancellationToken.None);

    public string? TryReadCurrentLine(
        string platformId,
        string? trackTitle,
        string? trackArtist,
        string? playerLabel,
        CancellationToken cancellationToken)
    {
        var processNames = platformId switch
        {
            "soda" => SodaProcesses,
            "netease" => NeteaseProcesses,
            "qq" => QqProcesses,
            "kugou" => KugouProcesses,
            _ => null
        };
        if (processNames is null) return null;

        lock (probeLock)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (IsCoolingDown) return null;

            try
            {
                var playerPids = FindPlayerPids(processNames, cancellationToken);
                if (playerPids.Count == 0) return null;

                var primaryTaskbar = FindWindow(PrimaryTaskbarClass, null);
                var scanTaskbar = platformId == "soda" &&
                    primaryTaskbar != IntPtr.Zero &&
                    IsWindowVisible(primaryTaskbar) &&
                    GetWindowRect(primaryTaskbar, out _);

                var playerWindowLimit = scanTaskbar ? MaxWindows - 1 : MaxWindows;
                var windows = FindPlayerWindows(
                    playerPids, primaryTaskbar, playerWindowLimit, cancellationToken);
                var candidates = new List<string>();

                foreach (var window in windows)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    if (IsCoolingDown) break;
                    ReadWindow(window, taskbar: false, playerPids, candidates, cancellationToken);
                }

                if (scanTaskbar && !IsCoolingDown)
                    ReadWindow(primaryTaskbar, taskbar: true, playerPids, candidates, cancellationToken);

                cancellationToken.ThrowIfCancellationRequested();
                return PlayerLiveLyricFilter.SelectBestLine(
                    candidates, trackTitle, trackArtist, playerLabel);
            }
            catch (Exception ex) when (ex is COMException or ElementNotAvailableException
                or InvalidOperationException or TimeoutException)
            {
                RegisterFailure();
                return null;
            }
            catch (Win32Exception)
            {
                return null;
            }
        }
    }

    private static HashSet<uint> FindPlayerPids(
        IEnumerable<string> processNames, CancellationToken cancellationToken)
    {
        var pids = new HashSet<uint>();
        foreach (var name in processNames)
        {
            cancellationToken.ThrowIfCancellationRequested();
            var processes = Process.GetProcessesByName(name);
            try
            {
                foreach (var process in processes)
                    pids.Add((uint)process.Id);
            }
            finally
            {
                foreach (var process in processes)
                    process.Dispose();
            }
        }

        return pids;
    }

    private static List<IntPtr> FindPlayerWindows(
        HashSet<uint> playerPids, IntPtr primaryTaskbar, int limit, CancellationToken cancellationToken)
    {
        var windows = new List<IntPtr>(limit);
        var taskbars = new List<IntPtr>();
        var className = new StringBuilder(64);
        if (primaryTaskbar != IntPtr.Zero)
            taskbars.Add(primaryTaskbar);

        _ = EnumWindows((window, _) =>
        {
            if (cancellationToken.IsCancellationRequested) return false;
            if (!IsWindowVisible(window)) return true;

            AddIfPlayerWindow(window);
            if (windows.Count >= limit) return false;

            if (window != primaryTaskbar &&
                GetClassName(window, className, className.Capacity) > 0 &&
                className.ToString() == SecondaryTaskbarClass)
            {
                taskbars.Add(window);
            }

            return true;
        }, IntPtr.Zero);

        foreach (var taskbar in taskbars)
        {
            if (windows.Count >= limit || cancellationToken.IsCancellationRequested) break;

            _ = EnumChildWindows(taskbar, (window, _) =>
            {
                if (cancellationToken.IsCancellationRequested) return false;
                if (IsWindowVisible(window)) AddIfPlayerWindow(window);
                return windows.Count < limit;
            }, IntPtr.Zero);
        }

        cancellationToken.ThrowIfCancellationRequested();
        return windows;

        void AddIfPlayerWindow(IntPtr window)
        {
            _ = GetWindowThreadProcessId(window, out var pid);
            if (!playerPids.Contains(pid) || !GetWindowRect(window, out var bounds)) return;

            var height = bounds.Bottom - bounds.Top;
            if (height is >= 14 and <= 240 && !windows.Contains(window))
                windows.Add(window);
        }
    }

    private void ReadWindow(
        IntPtr window, bool taskbar, HashSet<uint> playerPids, List<string> candidates,
        CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!TryAutomation(() => AutomationElement.FromHandle(window), out var root) || root is null)
            return;

        double taskbarLeftLimit = 0;
        if (taskbar)
        {
            if (!TryAutomation(() => root.Current.BoundingRectangle, out var bounds) ||
                bounds.IsEmpty || bounds.Width <= 0)
            {
                return;
            }

            taskbarLeftLimit = bounds.Left + bounds.Width * 0.52;
        }

        var walker = TreeWalker.RawViewWalker;
        var visited = 0;
        var taskbarTextElements = 0;
        Visit(root, depth: 0);

        bool CanVisit() =>
            visited < MaxNodesPerWindow &&
            (!taskbar || taskbarTextElements < MaxTaskbarTextElements) &&
            !cancellationToken.IsCancellationRequested &&
            !IsCoolingDown;

        void Visit(AutomationElement element, int depth)
        {
            visited++;
            if (!taskbar || depth > 0)
                CollectText(element);

            if (!CanVisit() || (taskbar && depth >= MaxTaskbarDepth) ||
                !TryAutomation(() => walker.GetFirstChild(element), out var child))
            {
                return;
            }

            while (child is not null && CanVisit())
            {
                var current = child;
                Visit(current, depth + 1);
                if (!CanVisit() ||
                    !TryAutomation(() => walker.GetNextSibling(current), out child))
                {
                    break;
                }
            }
        }

        void CollectText(AutomationElement element)
        {
            if (!TryAutomation(() => element.Current.ControlType, out var type)) return;
            if (taskbar)
            {
                if ((type != ControlType.Text && type != ControlType.Button && type != ControlType.Custom) ||
                    !TryAutomation(() => element.Current.ProcessId, out var pid) ||
                    !PlayerLiveLyricFilter.IsPlayerProcessId(pid, playerPids) ||
                    !TryAutomation(() => element.Current.BoundingRectangle, out var bounds) ||
                    bounds.IsEmpty || bounds.Width <= 0 || bounds.Height <= 0 ||
                    bounds.Left >= taskbarLeftLimit)
                {
                    return;
                }

                taskbarTextElements++;
            }
            else if (type != ControlType.Text && type != ControlType.Edit)
            {
                return;
            }

            if (!TryAutomation(() => element.Current.ClassName, out var className) ||
                HostClassNames.Any(host => className?.Contains(host, StringComparison.OrdinalIgnoreCase) == true))
            {
                return;
            }
            if (!TryAutomation(() => element.Current.Name, out var text)) return;

            if (string.IsNullOrWhiteSpace(text))
            {
                if ((type != ControlType.Text && type != ControlType.Edit) ||
                    !TryAutomation(() => element.TryGetCurrentPattern(ValuePattern.Pattern, out var pattern)
                        ? pattern as ValuePattern
                        : null, out var valuePattern) ||
                    valuePattern is null ||
                    !TryAutomation(() => valuePattern.Current.Value, out text))
                {
                    return;
                }
            }

            if (!string.IsNullOrWhiteSpace(text))
                candidates.Add(text);
        }
    }

    private bool IsCoolingDown => Stopwatch.GetTimestamp() < cooldownUntil;

    private bool TryAutomation<T>(Func<T> read, out T value)
    {
        value = default!;
        if (IsCoolingDown) return false;

        try
        {
            value = read();
            consecutiveFailures = 0;
            return true;
        }
        catch (Exception ex) when (ex is COMException or ElementNotAvailableException
            or InvalidOperationException or TimeoutException)
        {
            RegisterFailure();
            return false;
        }
    }

    private void RegisterFailure()
    {
        if (++consecutiveFailures < FailureLimit) return;

        consecutiveFailures = 0;
        cooldownUntil = Stopwatch.GetTimestamp() + 15 * Stopwatch.Frequency;
    }

    [return: MarshalAs(UnmanagedType.Bool)]
    private delegate bool EnumWindowCallback(IntPtr window, IntPtr state);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumWindows(EnumWindowCallback callback, IntPtr state);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool EnumChildWindows(IntPtr parent, EnumWindowCallback callback, IntPtr state);

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr window, out uint processId);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsWindowVisible(IntPtr window);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetWindowRect(IntPtr window, out NativeRect rect);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindow(string className, string? windowName);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(IntPtr window, StringBuilder className, int maxCount);

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeRect
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }
}
