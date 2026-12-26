using System.Collections.Concurrent;
using System.Net;
using MyConsolePad.Windows.Models;
using MyConsolePad.Windows.Protocol;

namespace MyConsolePad.Windows.Services;

public interface IVirtualController : IDisposable
{
    event Action<byte, byte>? RumbleReceived;
    void Connect();
    void SubmitInput(in InputPacket input);
}

public interface IVirtualControllerFactory : IDisposable
{
    bool IsDriverAvailable { get; }
    string StatusMessage { get; }
    bool TryInitialize();
    IVirtualController? CreateController(int playerSlot);
}

public sealed class DeviceManager : IDisposable
{
    public const int MaxPlayers = 4;

    private readonly IVirtualControllerFactory _controllerFactory;
    private readonly TimeSpan _deviceTimeout;
    private readonly PresetService? _presetService;
    private readonly object _lock = new();
    private readonly ConcurrentDictionary<string, DeviceSession> _sessionsById = new();
    private readonly ConcurrentDictionary<IPEndPoint, string> _deviceIdByEndpoint = new();

    public event Action<ConnectedDevice>? DeviceConnected;
    public event Action<ConnectedDevice>? DeviceDisconnected;
    public event Action<IPEndPoint, byte, byte>? RumbleTriggered;

    public DeviceManager(
        IVirtualControllerFactory controllerFactory,
        TimeSpan? deviceTimeout = null,
        PresetService? presetService = null)
    {
        _controllerFactory = controllerFactory;
        _deviceTimeout = deviceTimeout ?? TimeSpan.FromSeconds(12);
        _presetService = presetService;
    }

    public IReadOnlyList<ConnectedDevice> GetConnectedDevices()
    {
        return _sessionsById.Values
            .Select(s => s.Device)
            .OrderBy(d => d.PlayerSlot)
            .ToList();
    }

    public byte HandleHandshake(HandshakePacket handshake, IPEndPoint remoteEndPoint, DateTime utcNow)
    {
        lock (_lock)
        {
            if (_sessionsById.TryGetValue(handshake.DeviceId, out var existing))
            {
                if (existing.Device.EndPoint is not null)
                {
                    _deviceIdByEndpoint.TryRemove(existing.Device.EndPoint, out _);
                }

                existing.Device.DeviceName = handshake.DeviceName;
                existing.Device.Transport = handshake.Transport;
                existing.Device.BatteryPercent = handshake.BatteryPercent;
                existing.Device.IpAddress = remoteEndPoint.Address.ToString();
                existing.Device.Port = remoteEndPoint.Port;
                existing.Device.EndPoint = remoteEndPoint;
                existing.Device.LastSeenUtc = utcNow;
                existing.LastSequence = 0;
                _deviceIdByEndpoint[remoteEndPoint] = handshake.DeviceId;
                return (byte)existing.Device.PlayerSlot;
            }

            int freeSlot = FindFirstFreeSlot();
            if (freeSlot == 0)
            {
                return 0;
            }

            var device = new ConnectedDevice
            {
                DeviceId = handshake.DeviceId,
                DeviceName = handshake.DeviceName,
                PlayerSlot = freeSlot,
                Transport = handshake.Transport,
                IpAddress = remoteEndPoint.Address.ToString(),
                Port = remoteEndPoint.Port,
                BatteryPercent = handshake.BatteryPercent,
                LastSeenUtc = utcNow,
                EndPoint = remoteEndPoint
            };

            IVirtualController? controller = _controllerFactory.CreateController(freeSlot);
            if (controller is not null)
            {
                controller.RumbleReceived += (large, small) =>
                {
                    if (device.EndPoint is not null)
                    {
                        RumbleTriggered?.Invoke(device.EndPoint, large, small);
                    }
                };
                controller.Connect();
            }

            var session = new DeviceSession(device, controller);
            _sessionsById[handshake.DeviceId] = session;
            _deviceIdByEndpoint[remoteEndPoint] = handshake.DeviceId;

            DeviceConnected?.Invoke(device);
            return (byte)freeSlot;
        }
    }

    public bool HandleInput(InputPacket input, IPEndPoint remoteEndPoint, DateTime utcNow)
    {
        if (!_deviceIdByEndpoint.TryGetValue(remoteEndPoint, out string? deviceId) ||
            !_sessionsById.TryGetValue(deviceId, out var session))
        {
            return false;
        }

        if (input.SequenceNumber != 0 && input.SequenceNumber <= session.LastSequence)
        {
            return false;
        }

        InputPacket mappedInput = _presetService is not null
            ? _presetService.TransformInput(in input)
            : input;

        session.LastSequence = input.SequenceNumber;
        session.Device.LastSeenUtc = utcNow;
        session.Device.UpdateLastInput(in mappedInput);
        Interlocked.Increment(ref session.Device.PendingPacketCount);
        session.Device.PendingButtonsSummary = mappedInput.Buttons == XboxButtonMask.None
            ? "Idle"
            : mappedInput.Buttons.ToString();

        session.Controller?.SubmitInput(in mappedInput);
        return true;
    }

    public bool HandleHeartbeat(HeartbeatPacket heartbeat, IPEndPoint remoteEndPoint, DateTime utcNow)
    {
        if (!_deviceIdByEndpoint.TryGetValue(remoteEndPoint, out string? deviceId) ||
            !_sessionsById.TryGetValue(deviceId, out var session))
        {
            return false;
        }

        session.Device.LastSeenUtc = utcNow;
        if (heartbeat.BatteryPercent <= 100)
        {
            session.Device.BatteryPercent = heartbeat.BatteryPercent;
        }

        return true;
    }

    public bool HandleDisconnect(IPEndPoint remoteEndPoint)
    {
        lock (_lock)
        {
            if (!_deviceIdByEndpoint.TryRemove(remoteEndPoint, out string? deviceId))
            {
                return false;
            }

            return RemoveSession(deviceId);
        }
    }

    public int SweepTimedOutDevices(DateTime utcNow)
    {
        lock (_lock)
        {
            var expired = _sessionsById.Values
                .Where(s => utcNow - s.Device.LastSeenUtc > _deviceTimeout)
                .Select(s => s.Device.DeviceId)
                .ToList();

            int removed = 0;
            foreach (string id in expired)
            {
                if (RemoveSession(id))
                {
                    removed++;
                }
            }

            return removed;
        }
    }

    private int FindFirstFreeSlot()
    {
        var usedSlots = _sessionsById.Values.Select(s => s.Device.PlayerSlot).ToHashSet();
        for (int slot = 1; slot <= MaxPlayers; slot++)
        {
            if (!usedSlots.Contains(slot))
            {
                return slot;
            }
        }

        return 0;
    }

    private bool RemoveSession(string deviceId)
    {
        if (!_sessionsById.TryRemove(deviceId, out var session))
        {
            return false;
        }

        if (session.Device.EndPoint is not null)
        {
            _deviceIdByEndpoint.TryRemove(session.Device.EndPoint, out _);
        }

        session.Controller?.Dispose();
        DeviceDisconnected?.Invoke(session.Device);
        return true;
    }

    public void Dispose()
    {
        lock (_lock)
        {
            foreach (var session in _sessionsById.Values)
            {
                session.Controller?.Dispose();
                DeviceDisconnected?.Invoke(session.Device);
            }

            _sessionsById.Clear();
            _deviceIdByEndpoint.Clear();
        }
    }

    private sealed class DeviceSession(ConnectedDevice device, IVirtualController? controller)
    {
        public ConnectedDevice Device { get; } = device;
        public IVirtualController? Controller { get; } = controller;
        public uint LastSequence { get; set; }
    }
}
