using System.Runtime.InteropServices;
using LinkBudsSpeaker.Localization;

namespace LinkBudsSpeaker.Protocol;

public sealed record BluetoothDeviceInfo(string Name, string Address, bool Connected)
{
    public string DisplayName => $"{Name} · {Loc.Get(Connected ? "Status.Connected" : "Status.Disconnected")}";
}

/// <summary>Enumerates Bluetooth devices that are connected to, or paired with, this machine.</summary>
public static class BluetoothDevices
{
    private const int BLUETOOTH_MAX_NAME_SIZE = 248;

    [StructLayout(LayoutKind.Sequential)]
    private struct BluetoothFindRadioParams
    {
        public int Size;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct BluetoothDeviceSearchParams
    {
        public int Size;
        public int ReturnAuthenticated;
        public int ReturnRemembered;
        public int ReturnUnknown;
        public int ReturnConnected;
        public int IssueInquiry;
        public byte TimeoutMultiplier;
        public IntPtr Radio;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct SystemTime
    {
        public ushort Year, Month, DayOfWeek, Day, Hour, Minute, Second, Milliseconds;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    private struct BluetoothDeviceInfoNative
    {
        public int Size;
        public ulong Address;
        public uint ClassOfDevice;
        public int Connected;
        public int Remembered;
        public int Authenticated;
        public SystemTime LastSeen;
        public SystemTime LastUsed;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = BLUETOOTH_MAX_NAME_SIZE)]
        public string Name;
    }

    [DllImport("bthprops.cpl", SetLastError = true)]
    private static extern IntPtr BluetoothFindFirstRadio(ref BluetoothFindRadioParams parameters, out IntPtr radio);

    [DllImport("bthprops.cpl", SetLastError = true)]
    private static extern bool BluetoothFindNextRadio(IntPtr findHandle, out IntPtr radio);

    [DllImport("bthprops.cpl", SetLastError = true)]
    private static extern bool BluetoothFindRadioClose(IntPtr findHandle);

    [DllImport("bthprops.cpl", SetLastError = true)]
    private static extern IntPtr BluetoothFindFirstDevice(ref BluetoothDeviceSearchParams parameters, ref BluetoothDeviceInfoNative info);

    [DllImport("bthprops.cpl", SetLastError = true)]
    private static extern bool BluetoothFindNextDevice(IntPtr findHandle, ref BluetoothDeviceInfoNative info);

    [DllImport("bthprops.cpl", SetLastError = true)]
    private static extern bool BluetoothFindDeviceClose(IntPtr findHandle);

    /// <summary>Connected devices first, then Sony devices that are merely paired (a stereo-pair
    /// slave shows up as paired + not connected, because the master relays it).</summary>
    public static List<BluetoothDeviceInfo> GetDevices()
    {
        var connected = Query(connectedOnly: true);
        var paired = Query(connectedOnly: false);

        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var result = new List<BluetoothDeviceInfo>();

        foreach (var device in connected)
        {
            if (seen.Add(device.Address)) result.Add(device with { Connected = true });
        }

        foreach (var device in paired)
        {
            if (!IsInteresting(device.Name)) continue;
            if (seen.Add(device.Address)) result.Add(device with { Connected = false });
        }

        return result;
    }

    private static bool IsInteresting(string name)
    {
        var lower = name.ToLowerInvariant();
        return lower.Contains("linkbuds") || lower.Contains("srs-") || lower.Contains("sony")
               || lower.Contains("wh-") || lower.Contains("wf-");
    }

    private static List<BluetoothDeviceInfo> Query(bool connectedOnly)
    {
        var result = new List<BluetoothDeviceInfo>();
        var radioParams = new BluetoothFindRadioParams { Size = Marshal.SizeOf<BluetoothFindRadioParams>() };
        var radioFind = BluetoothFindFirstRadio(ref radioParams, out var radio);
        if (radioFind == IntPtr.Zero) return result;

        try
        {
            do
            {
                var search = new BluetoothDeviceSearchParams
                {
                    Size = Marshal.SizeOf<BluetoothDeviceSearchParams>(),
                    ReturnAuthenticated = connectedOnly ? 0 : 1,
                    ReturnRemembered = connectedOnly ? 0 : 1,
                    ReturnUnknown = 0,
                    ReturnConnected = 1,
                    IssueInquiry = 0,
                    TimeoutMultiplier = 0,
                    Radio = radio
                };

                var info = new BluetoothDeviceInfoNative { Size = Marshal.SizeOf<BluetoothDeviceInfoNative>() };
                var deviceFind = BluetoothFindFirstDevice(ref search, ref info);
                if (deviceFind == IntPtr.Zero) continue;

                try
                {
                    do
                    {
                        result.Add(new BluetoothDeviceInfo(info.Name, FormatAddress(info.Address), connectedOnly));
                    } while (BluetoothFindNextDevice(deviceFind, ref info));
                }
                finally
                {
                    BluetoothFindDeviceClose(deviceFind);
                }
            } while (BluetoothFindNextRadio(radioFind, out radio));
        }
        finally
        {
            BluetoothFindRadioClose(radioFind);
        }

        return result;
    }

    private static string FormatAddress(ulong address)
    {
        var bytes = BitConverter.GetBytes(address);
        var parts = new string[6];
        for (var i = 0; i < 6; i++)
            parts[i] = bytes[5 - i].ToString("X2");
        return string.Join(':', parts);
    }
}
