using System.Collections.Concurrent;
using System.Net;
using MyConsolePad.Linux.Protocol;

namespace MyConsolePad.Linux.Services;

public sealed record ConnectedDeviceInfo(
    string DeviceId,
    string DeviceName,
    int PlayerSlot,
    ConnectionTransport Transport,
    IPEndPoint EndPoint,
    byte BatteryPercent,
    DateTime LastSeenUtc);

public sealed class DeviceManager : IDisposable
{
    public const int MaxPlayers = 4;

    private readonly IVirtualControllerFactory _controllerFactory;
    private readonly TimeSpan _deviceTimeout;
    private readonly object _lock = new();
    private readonly ConcurrentDictionary<string, DeviceSession> _sessionsById = new();
    private readonly ConcurrentDictionary<IPEndPoint, string> _deviceIdByEndpoint = new();

    public event Action<ConnectedDeviceInfo>? DeviceConnected;
    public event Action<ConnectedDeviceInfo>? DeviceDisconnected;

    public DeviceManager(IVirtualControllerFactory controllerFactory, TimeSpan? deviceTimeout = null)
    {
        _controllerFactory = controllerFactory;
        _deviceTimeout = deviceTimeout ?? TimeSpan.FromSeconds(4);
    }

    public IReadOnlyList<ConnectedDeviceInfo> GetConnectedDevices()
    {
        return _sessionsById.Values
            .Select(s => s.Info)
            .OrderBy(d => d.PlayerSlot)
            .ToList();
    }

    public byte HandleHandshake(HandshakePacket handshake, IPEndPoint remoteEndPoint, DateTime utcNow)
    {
        lock (_lock)
        {
            if (_sessionsById.TryGetValue(handshake.DeviceId, out var existing))
            {
                _deviceIdByEndpoint.TryRemove(existing.Info.EndPoint, out _);
                existing.Info = existing.Info with
                {
                    DeviceName = handshake.DeviceName,
                    Transport = handshake.Transport,
                    EndPoint = remoteEndPoint,
                    BatteryPercent = handshake.BatteryPercent,
                    LastSeenUtc = utcNow
                };
                _deviceIdByEndpoint[remoteEndPoint] = handshake.DeviceId;
                return (byte)existing.Info.PlayerSlot;
            }

            int freeSlot = FindFirstFreeSlot();
            if (freeSlot == 0)
            {
                return 0;
            }

            var info = new ConnectedDeviceInfo(
                handshake.DeviceId,
                handshake.DeviceName,
                freeSlot,
                handshake.Transport,
                remoteEndPoint,
                handshake.BatteryPercent,
                utcNow);

            IVirtualController? controller = _controllerFactory.CreateController(freeSlot);
            controller?.Connect();

            _sessionsById[handshake.DeviceId] = new DeviceSession(info, controller);
            _deviceIdByEndpoint[remoteEndPoint] = handshake.DeviceId;
            DeviceConnected?.Invoke(info);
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

        session.Info = session.Info with { LastSeenUtc = utcNow };
        session.Controller?.SubmitInput(in input);
        return true;
    }

    public bool HandleHeartbeat(HeartbeatPacket heartbeat, IPEndPoint remoteEndPoint, DateTime utcNow)
    {
        if (!_deviceIdByEndpoint.TryGetValue(remoteEndPoint, out string? deviceId) ||
            !_sessionsById.TryGetValue(deviceId, out var session))
        {
            return false;
        }

        byte battery = heartbeat.BatteryPercent <= 100
            ? heartbeat.BatteryPercent
            : session.Info.BatteryPercent;

        session.Info = session.Info with
        {
            LastSeenUtc = utcNow,
            BatteryPercent = battery
        };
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

    public bool DisconnectSlot(int playerSlot)
    {
        lock (_lock)
        {
            var match = _sessionsById.Values.FirstOrDefault(s => s.Info.PlayerSlot == playerSlot);
            return match is not null && RemoveSession(match.Info.DeviceId);
        }
    }

    public int SweepTimedOutDevices(DateTime utcNow)
    {
        lock (_lock)
        {
            var expired = _sessionsById.Values
                .Where(s => utcNow - s.Info.LastSeenUtc > _deviceTimeout)
                .Select(s => s.Info.DeviceId)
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
        var used = _sessionsById.Values.Select(s => s.Info.PlayerSlot).ToHashSet();
        for (int slot = 1; slot <= MaxPlayers; slot++)
        {
            if (!used.Contains(slot))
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

        _deviceIdByEndpoint.TryRemove(session.Info.EndPoint, out _);
        session.Controller?.Dispose();
        DeviceDisconnected?.Invoke(session.Info);
        return true;
    }

    public void Dispose()
    {
        lock (_lock)
        {
            foreach (var session in _sessionsById.Values)
            {
                session.Controller?.Dispose();
                DeviceDisconnected?.Invoke(session.Info);
            }

            _sessionsById.Clear();
            _deviceIdByEndpoint.Clear();
        }
    }

    private sealed class DeviceSession(ConnectedDeviceInfo info, IVirtualController? controller)
    {
        public ConnectedDeviceInfo Info { get; set; } = info;
        public IVirtualController? Controller { get; } = controller;
    }
}
