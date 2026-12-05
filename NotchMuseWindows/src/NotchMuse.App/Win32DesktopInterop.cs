using System.Runtime.InteropServices;
using System.Windows.Interop;
using System.Windows.Media;

namespace NotchMuse.App;

internal static class Win32DesktopInterop
{
    private const uint MonitorInfoPrimary = 1;
    private const uint MonitorDefaultToPrimary = 1;
    private const uint MonitorDefaultToNearest = 2;
    private const uint CcRgbInit = 0x0001;
    private const uint CcFullOpen = 0x0002;
    private static readonly uint[] CustomColors = new uint[16];

    internal sealed record Monitor(NativeMethods.Rect Bounds, NativeMethods.Rect WorkArea, string DeviceName, bool IsPrimary);

    public static IReadOnlyList<Monitor> GetMonitors()
    {
        var monitors = new List<Monitor>();
        _ = NativeMethods.EnumDisplayMonitors(IntPtr.Zero, IntPtr.Zero, (handle, _, _, _) =>
        {
            if (ReadMonitor(handle) is { } monitor) monitors.Add(monitor);
            return true;
        }, IntPtr.Zero);
        return monitors;
    }

    public static Monitor? GetPrimaryMonitor() =>
        ReadMonitor(NativeMethods.MonitorFromPoint(default, MonitorDefaultToPrimary));

    public static Monitor? GetMonitorAtPoint(int x, int y) =>
        ReadMonitor(NativeMethods.MonitorFromPoint(new NativeMethods.Point(x, y), MonitorDefaultToNearest));

    private static unsafe Monitor? ReadMonitor(IntPtr handle)
    {
        var info = new NativeMethods.MonitorInfo { Size = (uint)sizeof(NativeMethods.MonitorInfo) };
        if (handle == IntPtr.Zero || !NativeMethods.GetMonitorInfo(handle, ref info)) return null;
        return new Monitor(info.Bounds, info.WorkArea, new string(info.DeviceName),
            (info.Flags & MonitorInfoPrimary) != 0);
    }

    public static unsafe bool TryPickColor(IntPtr owner, Color current, out string hex)
    {
        fixed (uint* customColors = CustomColors)
        {
            var dialog = new NativeMethods.ChooseColorData
            {
                Size = (uint)sizeof(NativeMethods.ChooseColorData),
                Owner = owner,
                Result = (uint)(current.R | (current.G << 8) | (current.B << 16)),
                CustomColors = customColors,
                Flags = CcFullOpen | CcRgbInit
            };
            if (NativeMethods.ChooseColor(ref dialog))
            {
                var rgb = dialog.Result;
                hex = $"#{rgb & 255:X2}{(rgb >> 8) & 255:X2}{(rgb >> 16) & 255:X2}";
                return true;
            }
        }

        hex = "";
        return false;
    }
}

internal sealed class Win32TrayIcon : IDisposable
{
    private const uint NimAdd = 0;
    private const uint NimModify = 1;
    private const uint NimDelete = 2;
    private const uint NifMessage = 0x0001;
    private const uint NifIcon = 0x0002;
    private const uint NifTip = 0x0004;
    private const uint NifInfo = 0x0010;
    private const uint IconId = 1;
    private const int IdiApplication = 32512;
    private const int WsPopup = unchecked((int)0x80000000);
    private const int TrayCallback = 0x8001; // WM_APP + 1
    private const int WmLeftButtonUp = 0x0202;
    private const int WmLeftButtonDoubleClick = 0x0203;
    private const int WmRightButtonUp = 0x0205;
    private const uint WmNull = 0;
    private const uint MfSeparator = 0x0800;
    private const uint TpmRightButton = 0x0002;
    private const uint TpmNoNotify = 0x0080;
    private const uint TpmReturnCmd = 0x0100;

    private readonly HwndSource source;
    private readonly Action restore;
    private readonly (string Label, Action? Action)[] items;
    private readonly uint taskbarCreated = NativeMethods.RegisterWindowMessage("TaskbarCreated");
    private readonly IntPtr icon;
    private readonly bool ownsIcon;
    private bool disposed;

    public Win32TrayIcon(Action restore, (string Label, Action? Action)[] items)
    {
        this.restore = restore;
        this.items = items;
        // A hidden top-level window receives TaskbarCreated when Explorer restarts.
        source = new HwndSource(new HwndSourceParameters("NotchMuse notification icon") { WindowStyle = WsPopup });
        icon = ExtractAppIcon();
        ownsIcon = icon != IntPtr.Zero;
        if (!ownsIcon) icon = NativeMethods.LoadIcon(IntPtr.Zero, (IntPtr)IdiApplication);
        source.AddHook(WindowMessageHook);
        AddIcon();
    }

    public bool IsVisible { get; private set; }

    private static unsafe IntPtr ExtractAppIcon()
    {
        const int MaxPath = 260;
        if (Environment.ProcessPath is not { Length: < MaxPath } path) return IntPtr.Zero;
        Span<char> buffer = stackalloc char[MaxPath];
        buffer.Clear();
        path.AsSpan().CopyTo(buffer);
        ushort index = 0;
        fixed (char* iconPath = buffer)
            return NativeMethods.ExtractAssociatedIcon(NativeMethods.GetModuleHandle(null), iconPath, ref index);
    }

    private unsafe NativeMethods.NotifyIconData CreateData(uint flags) => new()
    {
        Size = (uint)sizeof(NativeMethods.NotifyIconData),
        Window = source.Handle,
        Id = IconId,
        Flags = flags
    };

    private unsafe void AddIcon()
    {
        var data = CreateData(NifMessage | NifIcon | NifTip);
        data.CallbackMessage = TrayCallback;
        data.Icon = icon;
        "NotchMuse".AsSpan().CopyTo(new Span<char>(data.Tip, 128));
        IsVisible = NativeMethods.ShellNotifyIcon(NimAdd, ref data);
    }

    public unsafe bool ShowBalloonTip(string title, string text)
    {
        if (!IsVisible) return false;
        var data = CreateData(NifInfo);
        title.AsSpan(0, Math.Min(title.Length, 63)).CopyTo(new Span<char>(data.InfoTitle, 64));
        text.AsSpan(0, Math.Min(text.Length, 255)).CopyTo(new Span<char>(data.Info, 256));
        return NativeMethods.ShellNotifyIcon(NimModify, ref data);
    }

    private IntPtr WindowMessageHook(IntPtr hwnd, int message, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (taskbarCreated != 0 && message == taskbarCreated)
        {
            AddIcon();
        }
        else if (message == TrayCallback && wParam == (IntPtr)IconId)
        {
            switch (lParam.ToInt32())
            {
                case WmLeftButtonUp:
                case WmLeftButtonDoubleClick:
                    restore();
                    break;
                case WmRightButtonUp:
                    ShowMenu(hwnd);
                    break;
            }
            handled = true;
        }
        return IntPtr.Zero;
    }

    private void ShowMenu(IntPtr hwnd)
    {
        if (!NativeMethods.GetCursorPos(out var cursor)) return;
        var menu = NativeMethods.CreatePopupMenu();
        if (menu == IntPtr.Zero) return;

        uint selected;
        try
        {
            for (var i = 0; i < items.Length; i++)
            {
                var (label, action) = items[i];
                if (!NativeMethods.AppendMenu(menu, action is null ? MfSeparator : 0, (nuint)(i + 1), label))
                    return;
            }

            _ = NativeMethods.SetForegroundWindow(hwnd);
            selected = NativeMethods.TrackPopupMenuEx(menu, TpmRightButton | TpmNoNotify | TpmReturnCmd,
                cursor.X, cursor.Y, hwnd, IntPtr.Zero);
            _ = NativeMethods.PostMessage(hwnd, WmNull, IntPtr.Zero, IntPtr.Zero);
        }
        finally
        {
            _ = NativeMethods.DestroyMenu(menu);
        }

        if (selected > 0 && selected <= items.Length)
            items[selected - 1].Action?.Invoke();
    }

    public void Dispose()
    {
        if (disposed) return;
        disposed = true;
        source.RemoveHook(WindowMessageHook);
        if (IsVisible)
        {
            var data = CreateData(0);
            _ = NativeMethods.ShellNotifyIcon(NimDelete, ref data);
            IsVisible = false;
        }
        source.Dispose();
        // LoadIcon returns a shared handle. Only the extracted icon is ours.
        if (ownsIcon) _ = NativeMethods.DestroyIcon(icon);
    }
}

internal static partial class NativeMethods
{
    [StructLayout(LayoutKind.Sequential)]
    internal readonly record struct Point(int X, int Y);

    [StructLayout(LayoutKind.Sequential)]
    internal readonly record struct Rect(int Left, int Top, int Right, int Bottom)
    {
        public int Width => Right - Left;
        public int Height => Bottom - Top;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal unsafe struct MonitorInfo
    {
        public uint Size;
        public Rect Bounds;
        public Rect WorkArea;
        public uint Flags;
        public fixed char DeviceName[32];
    }

    [StructLayout(LayoutKind.Sequential)]
    internal unsafe struct ChooseColorData
    {
        public uint Size;
        public IntPtr Owner;
        public IntPtr Instance;
        public uint Result;
        public uint* CustomColors;
        public uint Flags;
        public IntPtr CustomData;
        public IntPtr Hook;
        public IntPtr TemplateName;
    }

    [StructLayout(LayoutKind.Sequential)]
    internal unsafe struct NotifyIconData
    {
        public uint Size;
        public IntPtr Window;
        public uint Id;
        public uint Flags;
        public uint CallbackMessage;
        public IntPtr Icon;
        public fixed char Tip[128];
        public uint State;
        public uint StateMask;
        public fixed char Info[256];
        public uint TimeoutOrVersion;
        public fixed char InfoTitle[64];
        public uint InfoFlags;
        public Guid GuidItem;
        public IntPtr BalloonIcon;
    }

    [UnmanagedFunctionPointer(CallingConvention.Winapi)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal delegate bool MonitorEnumProc(IntPtr monitor, IntPtr hdc, IntPtr rect, IntPtr data);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool EnumDisplayMonitors(IntPtr hdc, IntPtr clip, MonitorEnumProc callback, IntPtr data);

    [LibraryImport("user32.dll", EntryPoint = "GetMonitorInfoW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool GetMonitorInfo(IntPtr monitor, ref MonitorInfo info);

    [LibraryImport("user32.dll")]
    internal static partial IntPtr MonitorFromPoint(Point point, uint flags);

    [LibraryImport("comdlg32.dll", EntryPoint = "ChooseColorW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool ChooseColor(ref ChooseColorData data);

    [LibraryImport("shell32.dll", EntryPoint = "Shell_NotifyIconW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool ShellNotifyIcon(uint operation, ref NotifyIconData data);

    [LibraryImport("shell32.dll", EntryPoint = "ExtractAssociatedIconW")]
    internal static unsafe partial IntPtr ExtractAssociatedIcon(IntPtr instance, char* path, ref ushort index);

    [LibraryImport("kernel32.dll", EntryPoint = "GetModuleHandleW", StringMarshalling = StringMarshalling.Utf16)]
    internal static partial IntPtr GetModuleHandle(string? name);

    [LibraryImport("user32.dll", EntryPoint = "LoadIconW")]
    internal static partial IntPtr LoadIcon(IntPtr instance, IntPtr resource);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool DestroyIcon(IntPtr icon);

    [LibraryImport("user32.dll", EntryPoint = "RegisterWindowMessageW", StringMarshalling = StringMarshalling.Utf16)]
    internal static partial uint RegisterWindowMessage(string name);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool GetCursorPos(out Point point);

    [LibraryImport("user32.dll")]
    internal static partial IntPtr CreatePopupMenu();

    [LibraryImport("user32.dll", EntryPoint = "AppendMenuW", StringMarshalling = StringMarshalling.Utf16)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool AppendMenu(IntPtr menu, uint flags, nuint id, string? label);

    [LibraryImport("user32.dll")]
    internal static partial uint TrackPopupMenuEx(IntPtr menu, uint flags, int x, int y, IntPtr window, IntPtr parameters);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool SetForegroundWindow(IntPtr window);

    [LibraryImport("user32.dll", EntryPoint = "PostMessageW")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool PostMessage(IntPtr window, uint message, IntPtr wParam, IntPtr lParam);

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static partial bool DestroyMenu(IntPtr menu);
}
