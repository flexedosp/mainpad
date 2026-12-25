using System.Buffers.Binary;
using System.Net;
using System.Text;
using MyConsolePad.Windows.Protocol;
using MyConsolePad.Windows.Services;

namespace MyConsolePad.Windows.Tests;

public class ProtocolAndDeviceManagerTests
{
    [Fact]
    public void TryParseHandshake_ValidPacket_ExtractsFields()
    {
        byte[] id = Encoding.UTF8.GetBytes("android-123");
        byte[] name = Encoding.UTF8.GetBytes("Samsung A54");
        byte[] buffer = new byte[5 + id.Length + name.Length];
        buffer[0] = (byte)PacketType.Handshake;
        buffer[1] = (byte)ConnectionTransport.WiFi;
        buffer[2] = 88;
        buffer[3] = (byte)id.Length;
        id.CopyTo(buffer, 4);
        buffer[4 + id.Length] = (byte)name.Length;
        name.CopyTo(buffer, 5 + id.Length);

        bool ok = GamepadProtocol.TryParseHandshake(buffer, out var packet);

        Assert.True(ok);
        Assert.Equal(ConnectionTransport.WiFi, packet.Transport);
        Assert.Equal((byte)88, packet.BatteryPercent);
        Assert.Equal("android-123", packet.DeviceId);
        Assert.Equal("Samsung A54", packet.DeviceName);
    }

    [Fact]
    public void TryParseInput_ValidPacket_ExtractsAxesAndButtons()
    {
        byte[] buffer = new byte[GamepadProtocol.InputPacketSize];
        buffer[0] = (byte)PacketType.Input;
        BinaryPrimitives.WriteUInt32LittleEndian(buffer.AsSpan(1, 4), 42);
        BinaryPrimitives.WriteUInt16LittleEndian(buffer.AsSpan(5, 2), (ushort)(XboxButtonMask.A | XboxButtonMask.RightShoulder));
        buffer[7] = 128;
        buffer[8] = 255;
        BinaryPrimitives.WriteInt16LittleEndian(buffer.AsSpan(9, 2), -16000);
        BinaryPrimitives.WriteInt16LittleEndian(buffer.AsSpan(11, 2), 32767);
        BinaryPrimitives.WriteInt16LittleEndian(buffer.AsSpan(13, 2), 1000);
        BinaryPrimitives.WriteInt16LittleEndian(buffer.AsSpan(15, 2), -2000);

        bool ok = GamepadProtocol.TryParseInput(buffer, out var packet);

        Assert.True(ok);
        Assert.Equal(42u, packet.SequenceNumber);
        Assert.Equal(XboxButtonMask.A | XboxButtonMask.RightShoulder, packet.Buttons);
        Assert.Equal((byte)128, packet.LeftTrigger);
        Assert.Equal((byte)255, packet.RightTrigger);
        Assert.Equal((short)-16000, packet.LeftStickX);
        Assert.Equal((short)32767, packet.LeftStickY);
        Assert.Equal((short)1000, packet.RightStickX);
        Assert.Equal((short)-2000, packet.RightStickY);
    }

    [Fact]
    public void DeviceManager_AssignsUpToFourSlots_AndSweepsTimeouts()
    {
        var factory = new FakeControllerFactory();
        using var manager = new DeviceManager(factory, TimeSpan.FromSeconds(4));
        var now = new DateTime(2026, 12, 24, 13, 0, 0, DateTimeKind.Utc);

        for (int i = 1; i <= 4; i++)
        {
            byte slot = manager.HandleHandshake(
                new HandshakePacket(ConnectionTransport.WiFi, 90, $"dev-{i}", $"Phone {i}"),
                new IPEndPoint(IPAddress.Loopback, 5000 + i),
                now);
            Assert.Equal((byte)i, slot);
        }

        // 5th device should be rejected (slot 0)
        byte fifthSlot = manager.HandleHandshake(
            new HandshakePacket(ConnectionTransport.Usb, 100, "dev-5", "Phone 5"),
            new IPEndPoint(IPAddress.Loopback, 5005),
            now);
        Assert.Equal((byte)0, fifthSlot);
        Assert.Equal(4, manager.GetConnectedDevices().Count);

        // Keep dev-1 alive via heartbeat, let dev-2..4 time out
        manager.HandleHeartbeat(new HeartbeatPacket(75, 123456), new IPEndPoint(IPAddress.Loopback, 5001), now.AddSeconds(3));
        int removed = manager.SweepTimedOutDevices(now.AddSeconds(5));

        Assert.Equal(3, removed);
        var remaining = manager.GetConnectedDevices();
        Assert.Single(remaining);
        Assert.Equal("dev-1", remaining[0].DeviceId);
        Assert.Equal((byte)75, remaining[0].BatteryPercent);
    }

    [Fact]
    public void DeviceManager_ReconnectingSameDeviceId_ReusesSlot()
    {
        var factory = new FakeControllerFactory();
        using var manager = new DeviceManager(factory);
        var now = DateTime.UtcNow;

        byte slot1 = manager.HandleHandshake(
            new HandshakePacket(ConnectionTransport.WiFi, 80, "same-phone", "Pixel"),
            new IPEndPoint(IPAddress.Parse("192.168.1.10"), 5100),
            now);
        byte slot2 = manager.HandleHandshake(
            new HandshakePacket(ConnectionTransport.Usb, 82, "same-phone", "Pixel"),
            new IPEndPoint(IPAddress.Parse("192.168.42.10"), 5200),
            now.AddSeconds(1));

        Assert.Equal((byte)1, slot1);
        Assert.Equal((byte)1, slot2);
        var devices = manager.GetConnectedDevices();
        Assert.Single(devices);
        Assert.Equal(ConnectionTransport.Usb, devices[0].Transport);
        Assert.Equal("192.168.42.10:5200", devices[0].EndpointDisplay);
    }

    private sealed class FakeControllerFactory : IVirtualControllerFactory
    {
        public bool IsDriverAvailable => true;
        public string StatusMessage => "Fake";
        public bool TryInitialize() => true;
        public IVirtualController CreateController(int playerSlot) => new FakeController();
        public void Dispose() { }
    }

    private sealed class FakeController : IVirtualController
    {
        public event Action<byte, byte>? RumbleReceived;
        public void Connect() { }
        public void SubmitInput(in InputPacket input) => _ = RumbleReceived;
        public void Dispose() { }
    }
}
