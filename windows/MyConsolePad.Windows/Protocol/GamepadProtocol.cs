using System.Buffers.Binary;
using System.Text;

namespace MyConsolePad.Windows.Protocol;

public enum PacketType : byte
{
    Handshake = 0x01,
    Input = 0x02,
    Heartbeat = 0x03,
    Disconnect = 0x04,
    HandshakeAck = 0x10,
    Rumble = 0x11,
    DiscoveryRequest = 0x20,
    DiscoveryResponse = 0x21
}

public enum ConnectionTransport : byte
{
    Unknown = 0,
    WiFi = 1,
    Usb = 2
}

[Flags]
public enum XboxButtonMask : ushort
{
    None = 0,
    DPadUp = 0x0001,
    DPadDown = 0x0002,
    DPadLeft = 0x0004,
    DPadRight = 0x0008,
    Start = 0x0010,
    Back = 0x0020,
    LeftThumb = 0x0040,
    RightThumb = 0x0080,
    LeftShoulder = 0x0100,
    RightShoulder = 0x0200,
    Guide = 0x0400,
    A = 0x1000,
    B = 0x2000,
    X = 0x4000,
    Y = 0x8000
}

public readonly record struct HandshakePacket(
    ConnectionTransport Transport,
    byte BatteryPercent,
    string DeviceId,
    string DeviceName);

public readonly record struct InputPacket(
    uint SequenceNumber,
    XboxButtonMask Buttons,
    byte LeftTrigger,
    byte RightTrigger,
    short LeftStickX,
    short LeftStickY,
    short RightStickX,
    short RightStickY);

public readonly record struct HeartbeatPacket(
    byte BatteryPercent,
    long ClientTimestampMs);

public static class GamepadProtocol
{
    public const int DefaultGamepadPort = 39515;
    public const int DefaultDiscoveryPort = 39516;
    public const int InputPacketSize = 17;
    public const int HeartbeatPacketSize = 10;

    private static ReadOnlySpan<byte> DiscoveryMagic => "MCPD"u8;

    public static bool TryParseHandshake(ReadOnlySpan<byte> data, out HandshakePacket packet)
    {
        packet = default;
        if (data.Length < 6 || data[0] != (byte)PacketType.Handshake)
        {
            return false;
        }

        var transport = Enum.IsDefined(typeof(ConnectionTransport), data[1])
            ? (ConnectionTransport)data[1]
            : ConnectionTransport.Unknown;
        byte battery = data[2];
        byte idLen = data[3];
        if (idLen == 0 || idLen > 64 || data.Length < 4 + idLen + 1)
        {
            return false;
        }

        string deviceId = Encoding.UTF8.GetString(data.Slice(4, idLen));
        byte nameLen = data[4 + idLen];
        if (nameLen == 0 || nameLen > 64 || data.Length < 5 + idLen + nameLen)
        {
            return false;
        }

        string deviceName = Encoding.UTF8.GetString(data.Slice(5 + idLen, nameLen));
        packet = new HandshakePacket(transport, battery, deviceId, deviceName);
        return true;
    }

    public static bool TryParseInput(ReadOnlySpan<byte> data, out InputPacket packet)
    {
        packet = default;
        if (data.Length < InputPacketSize || data[0] != (byte)PacketType.Input)
        {
            return false;
        }

        uint seq = BinaryPrimitives.ReadUInt32LittleEndian(data.Slice(1, 4));
        var buttons = (XboxButtonMask)BinaryPrimitives.ReadUInt16LittleEndian(data.Slice(5, 2));
        byte lt = data[7];
        byte rt = data[8];
        short lx = BinaryPrimitives.ReadInt16LittleEndian(data.Slice(9, 2));
        short ly = BinaryPrimitives.ReadInt16LittleEndian(data.Slice(11, 2));
        short rx = BinaryPrimitives.ReadInt16LittleEndian(data.Slice(13, 2));
        short ry = BinaryPrimitives.ReadInt16LittleEndian(data.Slice(15, 2));

        packet = new InputPacket(seq, buttons, lt, rt, lx, ly, rx, ry);
        return true;
    }

    public static bool TryParseHeartbeat(ReadOnlySpan<byte> data, out HeartbeatPacket packet)
    {
        packet = default;
        if (data.Length < HeartbeatPacketSize || data[0] != (byte)PacketType.Heartbeat)
        {
            return false;
        }

        byte battery = data[1];
        long timestamp = BinaryPrimitives.ReadInt64LittleEndian(data.Slice(2, 8));
        packet = new HeartbeatPacket(battery, timestamp);
        return true;
    }

    public static bool IsDiscoveryRequest(ReadOnlySpan<byte> data) =>
        data.Length >= 5 &&
        data[0] == (byte)PacketType.DiscoveryRequest &&
        data.Slice(1, 4).SequenceEqual(DiscoveryMagic);

    public static byte[] BuildHandshakeAck(byte assignedSlot) =>
        [(byte)PacketType.HandshakeAck, assignedSlot];

    public static byte[] BuildHeartbeatAck() =>
        [(byte)PacketType.Heartbeat];

    public static byte[] BuildDisconnect() =>
        [(byte)PacketType.Disconnect];

    public static byte[] BuildRumble(byte largeMotor, byte smallMotor) =>
        [(byte)PacketType.Rumble, largeMotor, smallMotor];

    public static byte[] BuildDiscoveryResponse(string hostName, ushort gamepadPort)
    {
        byte[] nameBytes = Encoding.UTF8.GetBytes(hostName);
        int nameLen = Math.Min(nameBytes.Length, 64);
        byte[] buffer = new byte[4 + nameLen];
        buffer[0] = (byte)PacketType.DiscoveryResponse;
        BinaryPrimitives.WriteUInt16LittleEndian(buffer.AsSpan(1, 2), gamepadPort);
        buffer[3] = (byte)nameLen;
        nameBytes.AsSpan(0, nameLen).CopyTo(buffer.AsSpan(4));
        return buffer;
    }
}
