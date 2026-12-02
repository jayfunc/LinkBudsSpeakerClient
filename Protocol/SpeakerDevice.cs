using System.Text;

namespace LinkBudsSpeaker.Protocol;

/// <summary>Charge status: 0 = on battery, 1 = charging, 3 = charge paused/completed
/// (seen at the 90% care limit and at 100%; 25 00 5a 03 / 25 00 64 03 in captures).</summary>
public sealed record BatteryInfo(int Level, byte ChargeStatus);

public sealed record EqState(byte Preset, int[] Bands);

public sealed record PairedDevice(string Address, string Name, int Slot, bool Playing);

/// <summary>Parsed "CS" status document (opcode 0x12), the same JSON the phone app renders.</summary>
public sealed record DeviceStatus(bool BatteryCare, string Codec);

/// <summary>
/// High-level operations for the Sony LinkBuds Speaker (SRS-LS1).
/// Only the features this speaker actually implements are exposed - it has no noise cancelling,
/// no ambient sound control and no VPT/sound-position, unlike the over-ear models.
/// </summary>
public sealed class SpeakerDevice : IDisposable
{
    public const byte Table1 = 0x0C;
    public const byte Table2 = 0x0E;

    /// <summary>Preset id the speaker accepts for a custom curve. Headphones use 0xA0; this
    /// device silently ignores 0xA0 and only stores 0xA1 (verified on hardware).</summary>
    public const byte CustomEqPreset = 0xA1;

    private readonly SonyTransport _transport = new();

    public SpeakerDevice()
    {
        _transport.Notification += OnNotification;
    }

    public event Action<BatteryInfo>? BatteryChanged;

    /// <summary>Only 25 00 is a usable notification: same layout as the 23 00 reply.
    /// The 25 0C / 25 0D frames fire when those settings change but their trailing byte is
    /// always 00 in captures (not the value), so setting state must be read back via 26/27.</summary>
    private void OnNotification(byte[] payload)
    {
        if (payload.Length < 4 || payload[0] != 0x25 || payload[1] != 0x00) return;
        BatteryChanged?.Invoke(new BatteryInfo(payload[2], payload[3]));
    }

    public bool IsConnected => _transport.IsConnected;
    public byte[]? InitReply { get; private set; }

    public bool Connect(string mac, out string error, Action<string>? log = null)
        => _transport.Connect(mac, 5, out error, log);

    public void Disconnect() => _transport.Disconnect();

    public void Dispose() => _transport.Dispose();

    /// <summary>Mandatory handshake. Byte 7 of the reply is the "command table 2" flag.</summary>
    public bool Init()
    {
        InitReply = _transport.Ask(Table1, new byte[] { 0x00, 0x00 }, 0x01);
        return InitReply is { Length: >= 8 };
    }

    public DeviceStatus? ReadStatus()
    {
        var reply = _transport.Ask(Table1, new byte[] { 0x12, 0x00 }, 0x13);
        if (reply is not { Length: > 3 }) return null;

        try
        {
            var json = Encoding.UTF8.GetString(reply, 2, reply.Length - 2);
            using var document = System.Text.Json.JsonDocument.Parse(json);
            var root = document.RootElement;
            var battery = root.GetProperty("battStatus");
            var bt = root.GetProperty("btInfo");

            return new DeviceStatus(
                battery.GetProperty("battCare").GetString() == "On",
                bt.GetProperty("codec").GetString() ?? "—");
        }
        catch
        {
            return null;
        }
    }

    public BatteryInfo? ReadBattery()
    {
        var reply = _transport.Ask(Table1, new byte[] { 0x22, 0x00 }, 0x23);
        if (reply is not { Length: >= 4 }) return null;
        return new BatteryInfo(reply[2], reply[3]);
    }

    public string? ReadFirmware()
    {
        var reply = _transport.Ask(Table1, new byte[] { 0x04, 0x02 }, 0x05);
        if (reply is not { Length: >= 4 }) return null;
        var length = Math.Min(reply[2], reply.Length - 3);
        return Encoding.ASCII.GetString(reply, 3, length);
    }

    public bool? ReadDsee()
    {
        var reply = _transport.Ask(Table1, new byte[] { 0xE6, 0x01 }, 0xE7);
        if (reply is not { Length: >= 3 }) return null;
        return reply[2] == 1;
    }

    /// <summary>Battery care: device value 0 = care on (stops at 90%), 1 = care off (charges to 100%).</summary>
    public bool? ReadBatteryCare() => ReadSetting(0x0C) switch { null => null, 0 => true, _ => false };

    /// <summary>Bluetooth standby / standby lamp. The raw value is inverted: 0 = standby on
    /// (red lamp while powered off), 1 = standby off. Verified against the phone app on hardware.</summary>
    public bool? ReadIndicatorLed() => ReadSetting(0x0D) switch { null => null, 0 => true, _ => false };

    public bool WriteBatteryCare(bool care) => WriteSetting(0x0C, (byte)(care ? 0 : 1));

    public bool WriteIndicatorLed(bool on) => WriteSetting(0x0D, (byte)(on ? 0 : 1));

    /// <summary>GET 26 &lt;id&gt; -&gt; RET 27 &lt;id&gt; &lt;value&gt;. (28 is the SET opcode, not a read.)</summary>
    private byte? ReadSetting(byte sub)
    {
        var reply = _transport.Ask(Table1, new byte[] { 0x26, sub }, 0x27, sub);
        return reply is { Length: >= 3 } ? reply[2] : null;
    }

    /// <summary>SET 28 &lt;id&gt; &lt;value&gt; -&gt; RET 29 &lt;id&gt; &lt;value&gt;. Turning Bluetooth standby
    /// off makes the speaker interpose a 99 confirmation first, answered inside
    /// <see cref="SonyTransport.Ask"/> — do not send any extra 98 frame on our own.</summary>
    private bool WriteSetting(byte sub, byte value)
    {
        var reply = _transport.Ask(Table1, new byte[] { 0x28, sub, value }, 0x29, sub);
        return reply is { Length: >= 3 } && reply[2] == value;
    }

    public bool WriteDsee(bool enabled)
        => _transport.Set(Table1, new byte[] { 0xE8, 0x01, (byte)(enabled ? 1 : 0) });

    public EqState? ReadEq()
    {
        var reply = _transport.Ask(Table1, new byte[] { 0x56, 0x00 }, 0x57);
        if (reply is not { Length: >= 4 }) return null;

        var count = reply[3];
        var bands = new List<int>(count);
        for (var i = 0; i < count && 4 + i < reply.Length; i++)
            bands.Add(reply[4 + i] - 10); // device stores 0..20 with a +10 bias

        return new EqState(reply[2], bands.ToArray());
    }

    /// <summary>Writes the six custom-EQ values (clear bass + 5 bands), each -10..+10 dB.</summary>
    public bool WriteEq(IReadOnlyList<int> bandsDb)
    {
        var payload = new List<byte> { 0x58, 0x00, CustomEqPreset, 0x06 };
        for (var i = 0; i < 6; i++)
        {
            var value = i < bandsDb.Count ? bandsDb[i] : 0;
            payload.Add((byte)(Math.Clamp(value, -10, 10) + 10));
        }
        return _transport.Set(Table1, payload.ToArray());
    }

    public List<PairedDevice> ReadPairedDevices()
    {
        var devices = new List<PairedDevice>();
        var reply = _transport.Ask(Table2, new byte[] { 0x36, 0x00 }, 0x37);
        if (reply is not { Length: >= 3 }) return devices;

        var count = reply[2];
        var pos = 3;
        for (var i = 0; i < count; i++)
        {
            if (pos + 19 > reply.Length) break;
            var address = Encoding.ASCII.GetString(reply, pos, 17);
            pos += 17;
            var slot = reply[pos++];
            var nameLength = reply[pos++];
            if (pos + nameLength > reply.Length) break;
            var name = Encoding.ASCII.GetString(reply, pos, nameLength);
            pos += nameLength;
            devices.Add(new PairedDevice(address, name, slot, false));
        }

        if (pos < reply.Length)
        {
            var playingSlot = reply[pos];
            for (var i = 0; i < devices.Count; i++)
                devices[i] = devices[i] with { Playing = devices[i].Slot == playingSlot && playingSlot != 0 };
        }

        return devices;
    }

    /// <summary>True when playback follows whichever device starts playing (false = pinned).</summary>
    public bool? ReadSourceSwitch()
    {
        var reply = _transport.Ask(Table2, new byte[] { 0x36, 0x01 }, 0x37);
        if (reply is not { Length: >= 3 }) return null;
        return reply[2] == 1;
    }

    public bool SetSourceSwitch(bool free)
        => _transport.Set(Table2, new byte[] { 0x38, 0x01, (byte)(free ? 1 : 0) });

    /// <summary>Asks the speaker to move playback to another paired device.</summary>
    public bool SwitchPlayback(string address)
    {
        if (address.Length != 17) return false;
        var payload = new List<byte> { 0x3C, 0x01 };
        payload.AddRange(Encoding.ASCII.GetBytes(address.ToUpperInvariant()));
        var reply = _transport.Ask(Table2, payload.ToArray(), 0x3D);
        return reply is { Length: >= 3 } && reply[2] == 0x00;
    }
}
