using System.Runtime.InteropServices;

namespace NotchMuse.App.Services;

internal static class KuGouAudio
{
    // Query only the default multimedia render endpoint, on the MTA polling worker.
    public static bool IsActive(HashSet<int> processes)
    {
        IDevices? devices = null;
        IDevice? device = null;
        IManager? manager = null;
        ISessions? sessions = null;
        try
        {
            devices = (IDevices)new DeviceEnumerator();
            devices.GetDefaultAudioEndpoint(0, 1, out device);
            var iid = typeof(IManager).GUID;
            device.Activate(ref iid, 23, 0, out var managerObj);
            manager = managerObj as IManager;
            if (manager == null) return false;
            manager.GetSessionEnumerator(out sessions);
            sessions.GetCount(out var count);
            for (var i = 0; i < count; i++)
            {
                ISessionControl? control = null;
                try
                {
                    sessions.GetSession(i, out control);
                    if (control is not ISession session) continue;
                    session.GetState(out var state);
                    if (state != 1) continue;
                    session.GetProcessId(out var pid);
                    if (processes.Contains(pid)) return true;
                }
                finally { Release(control); }
            }
        }
        catch (Exception e) when (e is COMException or InvalidCastException or InvalidOperationException) { }
        finally
        {
            Release(sessions);
            Release(manager);
            Release(device);
            Release(devices);
        }
        return false;
    }

    private static void Release(object? value)
    {
        if (value != null) Marshal.ReleaseComObject(value);
    }

    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    private class DeviceEnumerator { }

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IDevices
    {
        void EnumAudioEndpoints();
        void GetDefaultAudioEndpoint(int flow, int role, out IDevice device);
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IDevice
    {
        void Activate(ref Guid iid, int context, nint parameters, [MarshalAs(UnmanagedType.IUnknown)] out object manager);
    }

    [ComImport, Guid("77AA99A0-1BD6-484F-8B70-2C239C295283"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IManager
    {
        void GetAudioSessionControl();
        void GetSimpleAudioVolume();
        void GetSessionEnumerator(out ISessions sessions);
    }

    [ComImport, Guid("E2F5BB11-0570-40CA-ACDD-3AA01277DEE8"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface ISessions
    {
        void GetCount(out int count);
        void GetSession(int index, out ISessionControl session);
    }

    [ComImport, Guid("F4B1A599-7266-4319-A8CA-E70ACB11E8CD"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface ISessionControl { }

    // QueryInterface for IAudioSessionControl2 before accessing its extended slots.
    [ComImport, Guid("BFB7FF88-7239-4FC9-8FA2-07C950BE9C6D"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface ISession
    {
        void GetState(out int state);
        void GetDisplayName();
        void SetDisplayName();
        void GetIconPath();
        void SetIconPath();
        void GetGroupingParam();
        void SetGroupingParam();
        void RegisterAudioSessionNotification();
        void UnregisterAudioSessionNotification();
        void GetSessionIdentifier();
        void GetSessionInstanceIdentifier();
        void GetProcessId(out int pid);
    }
}
