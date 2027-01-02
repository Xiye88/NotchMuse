using System.Runtime.InteropServices;

namespace NotchMuse.App.Services;

internal static class KuGouAudio
{
    // Query render endpoints on the MTA polling worker.
    public static bool IsActive(HashSet<int> processes)
    {
        IDevices? devices = null;
        IDevice? defaultDevice = null;
        try
        {
            devices = (IDevices)new DeviceEnumerator();
            var active = CheckActiveEndpoints(devices, processes);
            if (active.HasValue) return active.Value;

            devices.GetDefaultAudioEndpoint(0, 1, out defaultDevice);
            return HasActiveSession(defaultDevice, processes);
        }
        catch (Exception e) when (IsAudioQueryFailure(e))
        {
            return false;
        }
        finally
        {
            Release(defaultDevice);
            Release(devices);
        }
    }

    // A null result requests a fallback to the default multimedia endpoint.
    private static bool? CheckActiveEndpoints(IDevices devices, HashSet<int> processes)
    {
        IDeviceCollection? collection = null;
        try
        {
            devices.EnumAudioEndpoints(0, 1, out collection);
            collection.GetCount(out var count);
            if (count == 0) return null;

            var enumerationFailed = false;
            for (uint i = 0; i < count; i++)
            {
                IDevice? device = null;
                try
                {
                    collection.Item(i, out device);
                    if (HasActiveSession(device, processes)) return true;
                }
                catch (Exception e) when (IsAudioQueryFailure(e))
                {
                    enumerationFailed = true;
                }
                finally
                {
                    Release(device);
                }
            }
            return enumerationFailed ? null : false;
        }
        catch (Exception e) when (IsAudioQueryFailure(e))
        {
            return null;
        }
        finally
        {
            Release(collection);
        }
    }

    private static bool HasActiveSession(IDevice device, HashSet<int> processes)
    {
        object? managerObject = null;
        ISessions? sessions = null;
        try
        {
            var iid = typeof(IManager).GUID;
            device.Activate(ref iid, 23, 0, out managerObject);
            if (managerObject is not IManager manager) return false;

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
                    if (!processes.Contains(pid)) continue;

                    if (control is IAudioMeterInformation meter)
                    {
                        meter.GetPeakValue(out var peak);
                        if (peak > 0.0001f) return true;
                    }
                    else
                    {
                        return true;
                    }
                }
                catch (Exception e) when (IsAudioQueryFailure(e)) { }
                finally
                {
                    Release(control);
                }
            }
        }
        catch (Exception e) when (IsAudioQueryFailure(e)) { }
        finally
        {
            Release(sessions);
            Release(managerObject);
        }
        return false;
    }

    private static bool IsAudioQueryFailure(Exception e) =>
        e is COMException or InvalidCastException or InvalidOperationException;

    private static void Release(object? value)
    {
        if (value != null) Marshal.ReleaseComObject(value);
    }

    [ComImport, Guid("BCDE0395-E52F-467C-8E3D-C4579291692E")]
    private class DeviceEnumerator { }

    [ComImport, Guid("A95664D2-9614-4F35-A746-DE8DB63617E6"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IDevices
    {
        void EnumAudioEndpoints(int flow, uint stateMask, out IDeviceCollection collection);
        void GetDefaultAudioEndpoint(int flow, int role, out IDevice device);
    }

    [ComImport, Guid("0BD7A1BE-7A1A-44DB-8397-CC5392387B5E"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IDeviceCollection
    {
        void GetCount(out uint count);
        void Item(uint index, out IDevice device);
    }

    [ComImport, Guid("D666063F-1587-4E43-81F1-B948E807363F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IDevice
    {
        void Activate(ref Guid iid, int context, nint parameters, [MarshalAs(UnmanagedType.IUnknown)] out object manager);
    }

    [ComImport, Guid("77AA99A0-1BD6-484F-8BC7-2C654C9A9B6F"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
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

    [ComImport, Guid("C02216F6-8C67-4B5B-9D00-D008E73E0064"), InterfaceType(ComInterfaceType.InterfaceIsIUnknown)]
    private interface IAudioMeterInformation
    {
        void GetPeakValue(out float peak);
    }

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
