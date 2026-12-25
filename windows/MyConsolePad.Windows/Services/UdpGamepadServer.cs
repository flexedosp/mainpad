using System.Net;
using System.Net.Sockets;
using MyConsolePad.Windows.Protocol;

namespace MyConsolePad.Windows.Services;

public sealed class UdpGamepadServer : IAsyncDisposable
{
    private readonly DeviceManager _deviceManager;
    private readonly int _gamepadPort;
    private readonly int _discoveryPort;
    private UdpClient? _gamepadSocket;
    private UdpClient? _discoverySocket;
    private CancellationTokenSource? _cts;
    private Task? _runTask;

    public UdpGamepadServer(
        DeviceManager deviceManager,
        int gamepadPort = GamepadProtocol.DefaultGamepadPort,
        int discoveryPort = GamepadProtocol.DefaultDiscoveryPort)
    {
        _deviceManager = deviceManager;
        _gamepadPort = gamepadPort;
        _discoveryPort = discoveryPort;

        _deviceManager.RumbleTriggered += OnRumbleTriggered;
        _deviceManager.DeviceDisconnected += OnDeviceDisconnected;
    }

    public void Start()
    {
        if (_cts is not null)
        {
            return;
        }

        _cts = new CancellationTokenSource();
        _gamepadSocket = new UdpClient(_gamepadPort);
        _discoverySocket = new UdpClient(_discoveryPort) { EnableBroadcast = true };
        IgnoreUdpConnReset(_gamepadSocket);
        IgnoreUdpConnReset(_discoverySocket);

        _runTask = Task.WhenAll(
            ReceiveGamepadLoopAsync(_cts.Token),
            ReceiveDiscoveryLoopAsync(_cts.Token),
            SweepTimeoutsLoopAsync(_cts.Token));
    }

    private async Task ReceiveGamepadLoopAsync(CancellationToken ct)
    {
        if (_gamepadSocket is null)
        {
            return;
        }

        while (!ct.IsCancellationRequested)
        {
            try
            {
                var result = await _gamepadSocket.ReceiveAsync(ct);
                ProcessGamepadPacket(result.Buffer, result.RemoteEndPoint);
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (ObjectDisposedException)
            {
                break;
            }
            catch
            {
                // Ignore malformed or transient socket errors on individual datagrams.
            }
        }
    }

    private void ProcessGamepadPacket(byte[] buffer, IPEndPoint remoteEndPoint)
    {
        if (buffer.Length == 0)
        {
            return;
        }

        var now = DateTime.UtcNow;
        switch ((PacketType)buffer[0])
        {
            case PacketType.Handshake when GamepadProtocol.TryParseHandshake(buffer, out var handshake):
            {
                byte slot = _deviceManager.HandleHandshake(handshake, remoteEndPoint, now);
                byte[] ack = GamepadProtocol.BuildHandshakeAck(slot);
                _gamepadSocket?.Send(ack, ack.Length, remoteEndPoint);
                break;
            }
            case PacketType.Input when GamepadProtocol.TryParseInput(buffer, out var input):
                _deviceManager.HandleInput(input, remoteEndPoint, now);
                break;
            case PacketType.Heartbeat when GamepadProtocol.TryParseHeartbeat(buffer, out var heartbeat):
                if (_deviceManager.HandleHeartbeat(heartbeat, remoteEndPoint, now))
                {
                    byte[] ack = GamepadProtocol.BuildHeartbeatAck();
                    _gamepadSocket?.Send(ack, ack.Length, remoteEndPoint);
                }
                break;
            case PacketType.Disconnect:
                _deviceManager.HandleDisconnect(remoteEndPoint);
                break;
        }
    }

    private async Task ReceiveDiscoveryLoopAsync(CancellationToken ct)
    {
        if (_discoverySocket is null)
        {
            return;
        }

        while (!ct.IsCancellationRequested)
        {
            try
            {
                var result = await _discoverySocket.ReceiveAsync(ct);
                if (GamepadProtocol.IsDiscoveryRequest(result.Buffer))
                {
                    byte[] response = GamepadProtocol.BuildDiscoveryResponse(
                        Environment.MachineName,
                        (ushort)_gamepadPort);
                    await _discoverySocket.SendAsync(response, response.Length, result.RemoteEndPoint);
                }
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (ObjectDisposedException)
            {
                break;
            }
            catch
            {
                // Ignore transient discovery errors.
            }
        }
    }

    private async Task SweepTimeoutsLoopAsync(CancellationToken ct)
    {
        using var timer = new PeriodicTimer(TimeSpan.FromMilliseconds(500));
        while (await timer.WaitForNextTickAsync(ct))
        {
            _deviceManager.SweepTimedOutDevices(DateTime.UtcNow);
        }
    }

    private static void IgnoreUdpConnReset(UdpClient client)
    {
        if (!OperatingSystem.IsWindows())
        {
            return;
        }

        try
        {
            const int SioUdpConnReset = -1744830452;
            client.Client.IOControl(SioUdpConnReset, [0], null);
        }
        catch
        {
            // Ignore if platform/socket does not support SIO_UDP_CONNRESET.
        }
    }

    private void OnRumbleTriggered(IPEndPoint target, byte largeMotor, byte smallMotor)
    {
        if (_gamepadSocket is null)
        {
            return;
        }

        byte[] packet = GamepadProtocol.BuildRumble(largeMotor, smallMotor);
        _ = _gamepadSocket.SendAsync(packet, packet.Length, target);
    }

    private void OnDeviceDisconnected(Models.ConnectedDevice device)
    {
        if (_gamepadSocket is null || device.EndPoint is null)
        {
            return;
        }

        try
        {
            byte[] packet = GamepadProtocol.BuildDisconnect();
            _gamepadSocket.Send(packet, packet.Length, device.EndPoint);
        }
        catch
        {
            // Best-effort notification to Android client.
        }
    }

    public async ValueTask DisposeAsync()
    {
        _deviceManager.RumbleTriggered -= OnRumbleTriggered;
        _deviceManager.DeviceDisconnected -= OnDeviceDisconnected;
        if (_cts is not null)
        {
            await _cts.CancelAsync();
            _cts.Dispose();
            _cts = null;
        }

        _gamepadSocket?.Dispose();
        _discoverySocket?.Dispose();

        if (_runTask is not null)
        {
            try
            {
                await _runTask;
            }
            catch
            {
                // Ignore shutdown exceptions.
            }
        }
    }
}
