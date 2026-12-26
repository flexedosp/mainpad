using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using MyConsolePad.Windows.Models;
using MyConsolePad.Windows.Protocol;
using MyConsolePad.Windows.Services;
using Color = System.Windows.Media.Color;

namespace MyConsolePad.Windows;

public partial class MainWindow : Window
{
    private readonly IVirtualControllerFactory _controllerFactory;
    private readonly PresetService _presetService;
    private readonly DeviceManager _deviceManager;
    private readonly UdpGamepadServer _server;
    private readonly ViGEmInstallerService _installerService = new();
    private readonly HotspotService _hotspotService = new();
    private readonly TrayIconService _trayIconService;
    private readonly EventWaitHandle _showWindowEvent;
    private readonly RegisteredWaitHandle _showWindowWaitHandle;
    private readonly DispatcherTimer _uiRefreshTimer;
    private readonly ObservableCollection<ConnectedDevice> _devices = [];
    private int _simCounter;
    private bool _isExiting;
    private bool _isTesterPageOpen;

    public MainWindow()
    {
        InitializeComponent();

        _controllerFactory = new ViGEmControllerFactory();
        _presetService = new PresetService();
        _deviceManager = new DeviceManager(_controllerFactory, presetService: _presetService);
        _server = new UdpGamepadServer(_deviceManager);
        _trayIconService = new TrayIconService();
        TesterView.Initialize(_deviceManager, _presetService);

        _trayIconService.OpenRequested += () => Dispatcher.Invoke(RestoreFromTray);
        _trayIconService.QuitRequested += () => Dispatcher.Invoke(QuitApplication);

        _showWindowEvent = new EventWaitHandle(false, EventResetMode.AutoReset, App.ShowWindowEventName);
        _showWindowWaitHandle = ThreadPool.RegisterWaitForSingleObject(
            _showWindowEvent,
            (_, _) => Dispatcher.Invoke(RestoreFromTray),
            null,
            -1,
            false);

        DevicesGrid.ItemsSource = _devices;
        _deviceManager.DeviceConnected += OnDeviceConnected;
        _deviceManager.DeviceDisconnected += OnDeviceDisconnected;

        _uiRefreshTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(200) };
        _uiRefreshTimer.Tick += (_, _) =>
        {
            foreach (var d in _devices)
            {
                d.FlushUiSnapshot();
            }
        };
        _uiRefreshTimer.Start();

        Loaded += MainWindow_Loaded;
        Closing += MainWindow_Closing;
        Closed += MainWindow_Closed;
    }

    private void MainWindow_Loaded(object sender, RoutedEventArgs e)
    {
        LocalIpText.Text = string.Join("  |  ", GetLocalIPv4Addresses());
        ApplyLanguage();
        UpdateDriverStatusUi();
        UpdateHotspotUi(_hotspotService.GetCurrentState());

        try
        {
            _server.Start();
        }
        catch (Exception ex)
        {
            ServerStatusText.Text = $"Server Error: {ex.Message}";
            ServerStatusText.Foreground = new SolidColorBrush(Color.FromRgb(248, 113, 113));
        }
    }

    private void UpdateDriverStatusUi()
    {
        DriverStatusText.Text = _controllerFactory.StatusMessage;
        DriverStatusText.Foreground = _controllerFactory.IsDriverAvailable
            ? new SolidColorBrush(Color.FromRgb(52, 211, 153))
            : new SolidColorBrush(Color.FromRgb(251, 191, 36));
        DriverActionPanel.Visibility = _controllerFactory.IsDriverAvailable
            ? Visibility.Collapsed
            : Visibility.Visible;
    }

    private async void DownloadViGEmButton_Click(object sender, RoutedEventArgs e)
    {
        DownloadViGEmButton.IsEnabled = false;
        RecheckDriverButton.IsEnabled = false;

        var progress = new Progress<string>(msg => DriverStatusText.Text = msg);
        try
        {
            await _installerService.DownloadAndInstallAsync(progress);
        }
        catch (Exception ex)
        {
            DriverStatusText.Text = $"Gagal mengunduh/install ViGEmBus: {ex.Message}";
            DriverStatusText.Foreground = new SolidColorBrush(Color.FromRgb(248, 113, 113));
            DownloadViGEmButton.IsEnabled = true;
            RecheckDriverButton.IsEnabled = true;
            return;
        }

        _controllerFactory.TryInitialize();
        UpdateDriverStatusUi();
        DownloadViGEmButton.IsEnabled = true;
        RecheckDriverButton.IsEnabled = true;
    }

    private void RecheckDriverButton_Click(object sender, RoutedEventArgs e)
    {
        _controllerFactory.TryInitialize();
        UpdateDriverStatusUi();
    }

    private void MainWindow_Closing(object? sender, CancelEventArgs e)
    {
        if (_isExiting)
        {
            return;
        }

        e.Cancel = true;
        Hide();
        _trayIconService.ShowRunningInBackgroundHint();
    }

    private void RestoreFromTray()
    {
        Show();
        if (WindowState == WindowState.Minimized)
        {
            WindowState = WindowState.Normal;
        }

        Activate();
    }

    private void QuitApplication()
    {
        _isExiting = true;
        Close();
    }

    private async void MainWindow_Closed(object? sender, EventArgs e)
    {
        _uiRefreshTimer.Stop();
        _showWindowWaitHandle.Unregister(null);
        _showWindowEvent.Dispose();
        _deviceManager.DeviceConnected -= OnDeviceConnected;
        _deviceManager.DeviceDisconnected -= OnDeviceDisconnected;
        _trayIconService.Dispose();
        await _server.DisposeAsync();
        _deviceManager.Dispose();
        _controllerFactory.Dispose();
        System.Windows.Application.Current.Shutdown();
    }

    private void OnDeviceConnected(ConnectedDevice device)
    {
        Dispatcher.Invoke(() =>
        {
            _devices.Add(device);
            UpdateDeviceCount();
        });
    }

    private void OnDeviceDisconnected(ConnectedDevice device)
    {
        Dispatcher.Invoke(() =>
        {
            _devices.Remove(device);
            UpdateDeviceCount();
        });
    }

    private void UpdateDeviceCount()
    {
        DeviceCountText.Text = $"{_devices.Count} / {DeviceManager.MaxPlayers} Player";
        EmptyStatePanel.Visibility = _devices.Count == 0
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    private void SimulateDeviceButton_Click(object sender, RoutedEventArgs e)
    {
        _simCounter++;
        var endpoint = new IPEndPoint(IPAddress.Parse($"192.168.1.{100 + _simCounter}"), 50000 + _simCounter);
        var handshake = new HandshakePacket(
            _simCounter % 2 == 1 ? ConnectionTransport.WiFi : ConnectionTransport.Usb,
            85,
            $"sim-device-{_simCounter}",
            $"Simulasi HP #{_simCounter}");

        _deviceManager.HandleHandshake(handshake, endpoint, DateTime.UtcNow);
        _deviceManager.HandleInput(
            new InputPacket(1, XboxButtonMask.A, 0, 0, 0, 0, 0, 0),
            endpoint,
            DateTime.UtcNow);
    }

    private void DisconnectSelectedButton_Click(object sender, RoutedEventArgs e)
    {
        if (DevicesGrid.SelectedItem is ConnectedDevice selected && selected.EndPoint is not null)
        {
            _deviceManager.HandleDisconnect(selected.EndPoint);
        }
    }

    private void TesterButton_Click(object sender, RoutedEventArgs e)
    {
        _isTesterPageOpen = !_isTesterPageOpen;
        DashboardGrid.Visibility = _isTesterPageOpen ? Visibility.Collapsed : Visibility.Visible;
        TesterView.Visibility = _isTesterPageOpen ? Visibility.Visible : Visibility.Collapsed;
        UpdateTesterButtonLabel();
    }

    private void UpdateTesterButtonLabel()
    {
        TesterButtonText.Text = _isTesterPageOpen
            ? LocalizationService.T("← Kembali ke Dashboard", "← Back to Dashboard")
            : LocalizationService.T("Controller Tester & Preset", "Controller Tester & Presets");
    }

    private void SettingsButton_Click(object sender, RoutedEventArgs e)
    {
        var settings = new SettingsWindow { Owner = this };
        if (settings.ShowDialog() == true)
        {
            ApplyLanguage();
        }
    }

    private void ApplyLanguage()
    {
        AppSubtitleText.Text = LocalizationService.T(
            "Virtual Xbox Controller dari Android",
            "Android Virtual Xbox Controller");
        SettingsText.Text = LocalizationService.T("Pengaturan", "Settings");
        UpdateTesterButtonLabel();
        TesterView.ApplyLanguage();
        NetworkCardTitle.Text = LocalizationService.T("ALAMAT PC & HOTSPOT", "PC ADDRESS & HOTSPOT");
        DriverCardTitle.Text = LocalizationService.T("DRIVER XBOX (VIGEMBUS)", "XBOX DRIVER (VIGEMBUS)");
        ConnectedDevicesTitle.Text = LocalizationService.T("PERANGKAT TERHUBUNG", "CONNECTED DEVICES");
        EmptyStateTitle.Text = LocalizationService.T("Belum ada HP terhubung", "No phones connected yet");
        EmptyStateSubtitle.Text = LocalizationService.T(
            "Buka MainPad di Android pada Wi-Fi yang sama, atau klik Simulasi HP.",
            "Open MainPad on Android on the same Wi-Fi, or click Simulate Phone.");
        FooterHintText.Text = LocalizationService.T(
            "Otomatis terputus jika tidak ada sinyal heartbeat selama 6 detik.",
            "Automatically disconnects if no heartbeat is received for 6 seconds.");
        SimulateButtonText.Text = LocalizationService.T("Simulasi HP", "Simulate Phone");
        DisconnectButtonText.Text = LocalizationService.T("Putuskan", "Disconnect");
        UpdateHotspotUi(_hotspotService.GetCurrentState());
    }

    private async void HotspotToggleButton_Click(object sender, RoutedEventArgs e)
    {
        HotspotToggleButton.IsEnabled = false;
        HotspotStatusText.Text = "Mengatur Mobile Hotspot...";
        var state = await _hotspotService.ToggleAsync();
        UpdateHotspotUi(state);
        LocalIpText.Text = string.Join("  |  ", GetLocalIPv4Addresses());
        HotspotToggleButton.IsEnabled = true;
    }

    private void UpdateHotspotUi(HotspotState state)
    {
        HotspotStatusText.Text = state.StatusText;
        HotspotStatusText.Foreground = state.IsOn
            ? new SolidColorBrush(Color.FromRgb(52, 211, 153))
            : new SolidColorBrush(Color.FromRgb(107, 114, 128));
        HotspotButtonText.Text = state.IsOn
            ? LocalizationService.T("Matikan Hotspot", "Turn Off Hotspot")
            : LocalizationService.T("Nyalakan Hotspot", "Turn On Hotspot");
        HotspotToggleButton.Background = state.IsOn
            ? new SolidColorBrush(Color.FromRgb(30, 58, 138))
            : new SolidColorBrush(Color.FromRgb(31, 41, 55));
    }

    private static IReadOnlyList<string> GetLocalIPv4Addresses()
    {
        var ips = NetworkInterface.GetAllNetworkInterfaces()
            .Where(ni => ni.OperationalStatus == OperationalStatus.Up &&
                         ni.NetworkInterfaceType != NetworkInterfaceType.Loopback &&
                         !ni.Description.Contains("Virtual", StringComparison.OrdinalIgnoreCase) &&
                         !ni.Name.Contains("vEthernet", StringComparison.OrdinalIgnoreCase))
            .SelectMany(ni => ni.GetIPProperties().UnicastAddresses)
            .Where(addr => addr.Address.AddressFamily == AddressFamily.InterNetwork)
            .Select(addr => addr.Address.ToString())
            .Distinct()
            .Take(3)
            .ToList();

        return ips.Count > 0 ? ips : ["127.0.0.1"];
    }
}
