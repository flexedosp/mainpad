using System.Buffers.Binary;
using System.Net;
using System.Text;
using MyConsolePad.Linux.Protocol;
using MyConsolePad.Linux.Services;

namespace MyConsolePad.Linux.Tests;

public class ProtocolAndDeviceManagerTests
{
    [Fact]
    public void TryParseInput_ValidPacket_ExtractsAxesAndButtons()
    {
        byte[] buffer = new byte[GamepadProtocol.InputPacketSize];
        buffer[0] = (byte)PacketType.Input;
        BinaryPrimitives.WriteUInt32LittleEndian(buffer.AsSpan(1, 4), 10);
        BinaryPrimitives.WriteUInt16LittleEndian(buffer.AsSpan(5, 2), (ushort)XboxButtonMask.A);
        buffer[7] = 200;
        buffer[8] = 50;
        BinaryPrimitives.WriteInt16LittleEndian(buffer.AsSpan(9, 2), -32768);
        BinaryPrimitives.WriteInt16LittleEndian(buffer.AsSpan(11, 2), 32767);

        bool ok = GamepadProtocol.TryParseInput(buffer, out var packet);

        Assert.True(ok);
        Assert.Equal(10u, packet.SequenceNumber);
        Assert.Equal(XboxButtonMask.A, packet.Buttons);
        Assert.Equal((byte)200, packet.LeftTrigger);
        Assert.Equal((byte)50, packet.RightTrigger);
        Assert.Equal((short)-32768, packet.LeftStickX);
        Assert.Equal((short)32767, packet.LeftStickY);
    }

    [Fact]
    public void DeviceManager_AssignsAndDisconnectsSlot()
    {
        var factory = new FakeControllerFactory();
        using var manager = new DeviceManager(factory, TimeSpan.FromSeconds(4));
        var ep = new IPEndPoint(IPAddress.Loopback, 5001);
        var now = DateTime.UtcNow;

        byte slot = manager.HandleHandshake(
            new HandshakePacket(ConnectionTransport.WiFi, 90, "linux-test-phone", "Pixel"),
            ep,
            now);

        Assert.Equal((byte)1, slot);
        Assert.Single(manager.GetConnectedDevices());
        Assert.True(manager.DisconnectSlot(1));
        Assert.Empty(manager.GetConnectedDevices());
    }

    private sealed class FakeControllerFactory : IVirtualControllerFactory
    {
        public bool IsDriverAvailable => true;
        public string StatusMessage => "Fake";
        public IVirtualController CreateController(int playerSlot) => new FakeController();
        public void Dispose() { }
    }

    private sealed class FakeController : IVirtualController
    {
        public void Connect() { }
        public void SubmitInput(in InputPacket input) { }
        public void Dispose() { }
    }
}
