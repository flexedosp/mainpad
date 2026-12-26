using System.ComponentModel;
using System.Net;
using System.Runtime.CompilerServices;
using MyConsolePad.Windows.Protocol;

namespace MyConsolePad.Windows.Models;

public sealed class ConnectedDevice : INotifyPropertyChanged
{
    private int _playerSlot;
    private string _deviceName = string.Empty;
    private ConnectionTransport _transport;
    private string _ipAddress = string.Empty;
    private int _port;
    private byte _batteryPercent = 255;
    private int _pingMs;
    private long _packetCount;
    private DateTime _lastSeenUtc;
    private string _lastButtonsSummary = "Idle";
    private readonly object _inputLock = new();
    private InputPacket _lastInput;

    public required string DeviceId { get; init; }

    public int PlayerSlot
    {
        get => _playerSlot;
        set => SetField(ref _playerSlot, value);
    }

    public string DeviceName
    {
        get => _deviceName;
        set => SetField(ref _deviceName, value);
    }

    public ConnectionTransport Transport
    {
        get => _transport;
        set
        {
            if (SetField(ref _transport, value))
            {
                OnPropertyChanged(nameof(TransportDisplay));
            }
        }
    }

    public string TransportDisplay => Transport switch
    {
        ConnectionTransport.WiFi => "Wi-Fi",
        ConnectionTransport.Usb => "USB",
        _ => "Unknown"
    };

    public string IpAddress
    {
        get => _ipAddress;
        set
        {
            if (SetField(ref _ipAddress, value))
            {
                OnPropertyChanged(nameof(EndpointDisplay));
            }
        }
    }

    public int Port
    {
        get => _port;
        set
        {
            if (SetField(ref _port, value))
            {
                OnPropertyChanged(nameof(EndpointDisplay));
            }
        }
    }

    public string EndpointDisplay => $"{IpAddress}:{Port}";

    public byte BatteryPercent
    {
        get => _batteryPercent;
        set
        {
            if (SetField(ref _batteryPercent, value))
            {
                OnPropertyChanged(nameof(BatteryDisplay));
            }
        }
    }

    public string BatteryDisplay => BatteryPercent <= 100 ? $"{BatteryPercent}%" : "N/A";

    public int PingMs
    {
        get => _pingMs;
        set => SetField(ref _pingMs, value);
    }

    public long PacketCount
    {
        get => _packetCount;
        set => SetField(ref _packetCount, value);
    }

    public DateTime LastSeenUtc
    {
        get => _lastSeenUtc;
        set => SetField(ref _lastSeenUtc, value);
    }

    public string LastButtonsSummary
    {
        get => _lastButtonsSummary;
        set => SetField(ref _lastButtonsSummary, value);
    }

    public long PendingPacketCount;
    public string PendingButtonsSummary = "Idle";

    public void UpdateLastInput(in InputPacket input)
    {
        lock (_inputLock)
        {
            _lastInput = input;
        }
    }

    public InputPacket GetLastInput()
    {
        lock (_inputLock)
        {
            return _lastInput;
        }
    }

    public void FlushUiSnapshot()
    {
        PacketCount = Interlocked.Read(ref PendingPacketCount);
        LastButtonsSummary = PendingButtonsSummary;
    }

    public IPEndPoint? EndPoint { get; set; }

    public event PropertyChangedEventHandler? PropertyChanged;

    private bool SetField<T>(ref T field, T value, [CallerMemberName] string? propertyName = null)
    {
        if (EqualityComparer<T>.Default.Equals(field, value))
        {
            return false;
        }

        field = value;
        OnPropertyChanged(propertyName);
        return true;
    }

    private void OnPropertyChanged([CallerMemberName] string? propertyName = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
}
