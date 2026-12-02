using System.Runtime.InteropServices;
using LinkBudsSpeaker.Localization;

namespace LinkBudsSpeaker.Protocol;

/// <summary>
/// RFCOMM/SPP transport for Sony's second-generation ("v2") headphone protocol.
/// Frames are: 3E &lt;escaped(type, seq, BE32 length, payload, checksum)&gt; 3C.
/// Every DATA frame the device sends must be acknowledged by the host.
/// A background reader owns recv: it acknowledges device frames, answers the
/// occasional 99 confirmation, routes replies to waiting requests, and raises
/// everything unsolicited as <see cref="Notification"/> (e.g. 25 00 battery).
/// </summary>
public sealed class SonyTransport : IDisposable
{
    public const string ServiceUuidV2 = "956C7B26-D49A-4BA8-B03F-B17D393CB6E2";

    private const int AF_BTH = 32;
    private const int SOCK_STREAM = 1;
    private const int BTHPROTO_RFCOMM = 3;
    private const int SOL_RFCOMM = 3;
    private const int SO_BTH_AUTHENTICATE = unchecked((int)0x80000001);
    private const int SO_BTH_ENCRYPT = 0x00000002;
    private const int SOL_SOCKET = 0xFFFF;
    private const int SO_RCVTIMEO = 0x1006;
    private const int WSAETIMEDOUT = 10060;

    private const int ResponseTimeout = 3000;

    private const byte DataMdr = 0x0C;   // command table 1
    private const byte DataMdr2 = 0x0E;  // command table 2

    [DllImport("ws2_32.dll")]
    private static extern int WSAStartup(ushort wVersionRequested, byte[] lpWSAData);

    [DllImport("ws2_32.dll")]
    private static extern IntPtr socket(int af, int type, int protocol);

    [DllImport("ws2_32.dll")]
    private static extern int connect(IntPtr s, byte[] name, int namelen);

    [DllImport("ws2_32.dll")]
    private static extern int send(IntPtr s, byte[] buf, int len, int flags);

    [DllImport("ws2_32.dll")]
    private static extern int recv(IntPtr s, byte[] buf, int len, int flags);

    [DllImport("ws2_32.dll")]
    private static extern int closesocket(IntPtr s);

    [DllImport("ws2_32.dll")]
    private static extern int setsockopt(IntPtr s, int level, int optname, ref int optval, int optlen);

    [DllImport("ws2_32.dll")]
    private static extern int WSAGetLastError();

    private static bool _wsaStarted;
    private static readonly object WsaLock = new();

    private readonly object _sendLock = new();
    private readonly object _pendingLock = new();
    private readonly List<PendingRequest> _pending = new();
    private TaskCompletionSource<bool>? _ackWaiter;
    private readonly List<byte> _buffer = new();   // reader thread only

    private IntPtr _socket = new(-1);
    private volatile byte _seq;
    private volatile bool _stopping;
    private Thread? _reader;

    public bool IsConnected => _socket != new IntPtr(-1);

    /// <summary>Unsolicited data frames from the device, e.g. 25 00 &lt;level&gt; &lt;charging&gt;.</summary>
    public event Action<byte[]>? Notification;

    private sealed class PendingRequest
    {
        public required Func<byte[], bool> Match { get; init; }

        public TaskCompletionSource<byte[]> Completion { get; } =
            new(TaskCreationOptions.RunContinuationsAsynchronously);
    }

    public static string Hex(byte[]? data)
    {
        if (data is null) return Loc.Get("Common.NoReply");
        return string.Join(' ', data.Select(b => b.ToString("X2")));
    }

    public static ulong ParseMac(string mac)
    {
        ulong value = 0;
        foreach (var part in mac.Split(':', '-'))
            value = (value << 8) + Convert.ToUInt64(part, 16);
        return value;
    }

    /// <summary>Connect with retries. The speaker accepts a single control link and needs a
    /// few seconds after the previous one closes, so a first-try failure is normal.</summary>
    public bool Connect(string mac, int attempts, out string error, Action<string>? log = null)
    {
        error = string.Empty;
        ulong address = ParseMac(mac);

        lock (WsaLock)
        {
            if (!_wsaStarted)
            {
                var wsa = new byte[512];
                WSAStartup(0x0202, wsa);
                _wsaStarted = true;
            }
        }

        for (var attempt = 1; attempt <= attempts; attempt++)
        {
            var sock = socket(AF_BTH, SOCK_STREAM, BTHPROTO_RFCOMM);
            if (sock == new IntPtr(-1))
            {
                error = Loc.Format("Transport.SocketFailed", WSAGetLastError());
                return false;
            }

            var timeout = 3000;
            setsockopt(sock, SOL_SOCKET, SO_RCVTIMEO, ref timeout, 4);
            var one = 1;
            setsockopt(sock, SOL_RFCOMM, SO_BTH_AUTHENTICATE, ref one, 4);
            setsockopt(sock, SOL_RFCOMM, SO_BTH_ENCRYPT, ref one, 4);

            var addressBuffer = BuildSockAddr(address, new Guid(ServiceUuidV2));
            var result = connect(sock, addressBuffer, addressBuffer.Length);
            if (result == 0)
            {
                _socket = sock;
                _seq = 0;
                _buffer.Clear();
                _stopping = false;
                _reader = new Thread(() => ReadLoop(sock)) { IsBackground = true, Name = "SonyTransportReader" };
                _reader.Start();
                log?.Invoke(Loc.Format("Transport.AttemptConnected", attempt));
                error = string.Empty;
                return true;
            }

            var err = WSAGetLastError();
            error = err switch
            {
                10064 => Loc.Get("Transport.Refused"),
                10049 => Loc.Get("Transport.NotFound"),
                10060 => Loc.Get("Transport.Timeout"),
                _ => Loc.Format("Transport.ConnectFailed", err)
            };
            closesocket(sock);
            log?.Invoke(Loc.Format("Transport.AttemptFailed", attempt, error));
            if (attempt < attempts) Thread.Sleep(2000);
        }

        return false;
    }

    public void Disconnect()
    {
        _stopping = true;
        var sock = Interlocked.Exchange(ref _socket, new IntPtr(-1));
        if (sock != new IntPtr(-1)) closesocket(sock);
        _reader?.Join(2000);
        _reader = null;
        _buffer.Clear();
        FailPending(Loc.Get("Transport.Disconnected"));
    }

    public void Dispose() => Disconnect();

    // Windows' SOCKADDR_BTH is packed to 30 bytes (ws2bth.h includes pshpack1.h).
    private static byte[] BuildSockAddr(ulong mac, Guid service)
    {
        var buffer = new byte[30];
        BitConverter.GetBytes((ushort)AF_BTH).CopyTo(buffer, 0);
        BitConverter.GetBytes(mac).CopyTo(buffer, 2);
        service.ToByteArray().CopyTo(buffer, 10);
        BitConverter.GetBytes(0u).CopyTo(buffer, 26);
        return buffer;
    }

    private static byte[] BuildFrame(byte type, byte seq, byte[] payload)
    {
        var body = new List<byte>(payload.Length + 7) { type, seq };
        var length = (uint)payload.Length;
        body.Add((byte)(length >> 24));
        body.Add((byte)(length >> 16));
        body.Add((byte)(length >> 8));
        body.Add((byte)length);
        body.AddRange(payload);

        byte checksum = 0;
        foreach (var b in body) checksum += b;
        body.Add(checksum);

        var frame = new List<byte>(body.Count + 2) { 0x3E };
        foreach (var b in body)
        {
            if (b is 0x3C or 0x3D or 0x3E)
            {
                frame.Add(0x3D);
                frame.Add((byte)(b - 0x10));
            }
            else
            {
                frame.Add(b);
            }
        }
        frame.Add(0x3C);
        return frame.ToArray();
    }

    private static byte[] Unescape(byte[] source, int start, int length)
    {
        var result = new List<byte>(length);
        for (var i = start; i < start + length; i++)
        {
            if (source[i] == 0x3D)
            {
                i++;
                result.Add((byte)(source[i] + 0x10));
            }
            else
            {
                result.Add(source[i]);
            }
        }
        return result.ToArray();
    }

    private sealed record Frame(byte Type, byte Seq, byte[] Payload);

    private bool TryParseFrame(out Frame? frame)
    {
        frame = null;
        var start = _buffer.IndexOf((byte)0x3E);
        if (start < 0)
        {
            _buffer.Clear();
            return false;
        }

        var end = -1;
        for (var i = start + 1; i < _buffer.Count; i++)
        {
            if (_buffer[i] == 0x3C) { end = i; break; }
        }

        if (end < 0)
        {
            if (start > 0) _buffer.RemoveRange(0, start);
            return false;
        }

        var body = Unescape(_buffer.ToArray(), start + 1, end - start - 1);
        _buffer.RemoveRange(0, end + 1);
        if (body.Length < 7) return false;

        var length = ((uint)body[2] << 24) | ((uint)body[3] << 16) | ((uint)body[4] << 8) | body[5];
        if (length + 7 > (uint)body.Length) return false;

        var payload = new byte[length];
        Array.Copy(body, 6, payload, 0, (int)length);
        frame = new Frame(body[0], body[1], payload);
        return true;
    }

    private void ReadLoop(IntPtr socket)
    {
        try
        {
            while (!_stopping)
            {
                var chunk = new byte[2048];
                var received = recv(socket, chunk, chunk.Length, 0);
                if (received == 0)
                {
                    FailPending(Loc.Get("Transport.LinkClosed"));
                    return;
                }
                if (received < 0)
                {
                    var err = WSAGetLastError();
                    if (err == WSAETIMEDOUT) continue;   // SO_RCVTIMEO idle tick
                    if (_stopping) return;
                    FailPending(Loc.Format("Transport.ReceiveFailed", err));
                    return;
                }

                for (var i = 0; i < received; i++) _buffer.Add(chunk[i]);
                DrainFrames();
            }
        }
        catch (SonyDisconnectedException ex)
        {
            FailPending(ex.Message);
        }
        catch (Exception ex) when (!_stopping)
        {
            FailPending(Loc.Format("Transport.ReceiveFailed", ex.Message));
        }
    }

    private void DrainFrames()
    {
        while (!_stopping && TryParseFrame(out var frame) && frame is not null)
            HandleFrame(frame);
    }

    private void HandleFrame(Frame frame)
    {
        if (frame.Type is DataMdr or DataMdr2)
        {
            SendRaw(BuildFrame(0x01, (byte)(1 - frame.Seq), Array.Empty<byte>()));

            // A risky setting write first gets "99 <a> <b> .."; the phone replies 98 <a> <b> 01.
            if (frame.Payload.Length >= 3 && frame.Payload[0] == 0x99)
            {
                SendRaw(BuildFrame(frame.Type, _seq, new byte[] { 0x98, frame.Payload[1], frame.Payload[2], 0x01 }));
                return;
            }

            PendingRequest? match = null;
            lock (_pendingLock)
            {
                foreach (var pending in _pending)
                {
                    if (!pending.Match(frame.Payload)) continue;
                    match = pending;
                    break;
                }
            }

            if (match is not null) match.Completion.TrySetResult(frame.Payload);
            else RaiseNotification(frame.Payload);
            return;
        }

        if (frame.Type == 0x01)
        {
            _seq = frame.Seq;
            TaskCompletionSource<bool>? ack;
            lock (_pendingLock)
            {
                ack = _ackWaiter;
                _ackWaiter = null;
            }
            ack?.TrySetResult(true);
        }
    }

    private void RaiseNotification(byte[] payload)
    {
        try
        {
            Notification?.Invoke(payload);
        }
        catch
        {
            // A subscriber error must not take down the reader thread.
        }
    }

    private void SendRequest(byte table, byte[] payload) => SendRaw(BuildFrame(table, _seq, payload));

    private void SendRaw(byte[] frame)
    {
        lock (_sendLock)
        {
            if (_socket == new IntPtr(-1)) throw new SonyDisconnectedException(Loc.Get("Transport.NotConnected"));
            var offset = 0;
            while (offset < frame.Length)
            {
                var sent = send(_socket, frame.Skip(offset).ToArray(), frame.Length - offset, 0);
                if (sent <= 0)
                {
                    throw new SonyDisconnectedException(Loc.Format("Transport.SendFailed", WSAGetLastError()));
                }
                offset += sent;
            }
        }
    }

    /// <summary>Sends an inquiry and returns the first reply whose first payload byte is
    /// <paramref name="retId"/> (and whose second byte is <paramref name="matchSub"/> when given).
    /// Returns null on timeout (feature not supported).</summary>
    public byte[]? Ask(byte table, byte[] payload, byte retId, byte? matchSub = null)
    {
        var pending = new PendingRequest
        {
            Match = data => data.Length > 0 && data[0] == retId &&
                            (matchSub is null || (data.Length > 1 && data[1] == matchSub.Value))
        };

        lock (_pendingLock) _pending.Add(pending);
        try
        {
            SendRequest(table, payload);
            return pending.Completion.Task.Wait(ResponseTimeout) ? pending.Completion.Task.Result : null;
        }
        catch (AggregateException ex) when (ex.InnerException is SonyDisconnectedException)
        {
            throw ex.InnerException;
        }
        finally
        {
            lock (_pendingLock) _pending.Remove(pending);
        }
    }

    /// <summary>Sends a SET command and waits for its ACK. SET replies never carry data.</summary>
    public bool Set(byte table, byte[] payload)
    {
        var ack = new TaskCompletionSource<bool>(TaskCreationOptions.RunContinuationsAsynchronously);
        lock (_pendingLock) _ackWaiter = ack;
        try
        {
            SendRequest(table, payload);
            return ack.Task.Wait(ResponseTimeout) && ack.Task.Result;
        }
        catch (AggregateException ex) when (ex.InnerException is SonyDisconnectedException)
        {
            throw ex.InnerException;
        }
        finally
        {
            lock (_pendingLock)
            {
                if (_ackWaiter == ack) _ackWaiter = null;
            }
        }
    }

    private void FailPending(string reason)
    {
        List<PendingRequest> pending;
        TaskCompletionSource<bool>? ack;
        lock (_pendingLock)
        {
            pending = new List<PendingRequest>(_pending);
            ack = _ackWaiter;
            _ackWaiter = null;
        }

        var error = new SonyDisconnectedException(reason);
        foreach (var item in pending) item.Completion.TrySetException(error);
        ack?.TrySetException(error);
    }
}

public class SonyDisconnectedException : Exception
{
    public SonyDisconnectedException(string message) : base(message) { }
}
