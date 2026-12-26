using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using MyConsolePad.Windows.Models;
using MyConsolePad.Windows.Protocol;
using MyConsolePad.Windows.Services;
using Brush = System.Windows.Media.Brush;
using Color = System.Windows.Media.Color;
using ComboBox = System.Windows.Controls.ComboBox;
using MessageBox = System.Windows.MessageBox;
using UserControl = System.Windows.Controls.UserControl;

namespace MyConsolePad.Windows.Views;

public partial class ControllerTesterView : UserControl
{
    private DeviceManager? _deviceManager;
    private PresetService? _presetService;
    private readonly DispatcherTimer _timer;
    private readonly Dictionary<XboxButtonMask, ComboBox> _buttonMapCombos = [];
    private int _selectedSlot = 1;
    private bool _suppressUiEvents;

    private static readonly Brush IdleSurface = new SolidColorBrush(Color.FromRgb(31, 41, 55));
    private static readonly Brush ActiveBlue = new SolidColorBrush(Color.FromRgb(37, 99, 235));
    private static readonly Brush ActiveGreen = new SolidColorBrush(Color.FromRgb(22, 163, 74));
    private static readonly Brush ActiveRed = new SolidColorBrush(Color.FromRgb(220, 38, 38));
    private static readonly Brush ActiveYellow = new SolidColorBrush(Color.FromRgb(202, 138, 4));
    private static readonly Brush RingIdle = new SolidColorBrush(Color.FromRgb(55, 65, 81));
    private static readonly Brush RingPressed = new SolidColorBrush(Color.FromRgb(52, 211, 153));
    private static readonly Brush KnobIdle = new SolidColorBrush(Color.FromRgb(59, 130, 246));
    private static readonly Brush KnobPressed = new SolidColorBrush(Color.FromRgb(52, 211, 153));

    public ControllerTesterView()
    {
        InitializeComponent();
        BuildButtonMappingRows();

        _timer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(16) };
        _timer.Tick += (_, _) => RefreshControllerState();

        IsVisibleChanged += (_, e) =>
        {
            if (e.NewValue is true)
            {
                SelectFirstConnectedSlotIfIdle();
                _timer.Start();
                RefreshControllerState();
            }
            else
            {
                _timer.Stop();
            }
        };
    }

    public void Initialize(DeviceManager deviceManager, PresetService presetService)
    {
        _deviceManager = deviceManager;
        _presetService = presetService;
        ReloadPresetList();
        LoadPresetIntoEditor(_presetService.GetActivePreset());
        ApplyLanguage();
    }

    public void ApplyLanguage()
    {
        ActivePresetLabel.Text = LocalizationService.T("Preset Aktif:", "Active Preset:");
        PresetNameLabel.Text = LocalizationService.T("Nama Preset:", "Preset Name:");
        SavePresetButton.Content = LocalizationService.T("Simpan Preset", "Save Preset");
        ResetPresetButton.Content = LocalizationService.T("Reset", "Reset");
        DeletePresetButton.Content = LocalizationService.T("Hapus", "Delete");
        ActiveLabel.Text = LocalizationService.T("OUTPUT AKTIF", "ACTIVE OUTPUT");
        ModifierTitleText.Text = LocalizationService.T("MODIFIKASI INPUT & REMAPPING", "INPUT MODIFIER & REMAPPING");
        InvertLeftYCheck.Content = LocalizationService.T("Invert Analog Kiri Y", "Invert Left Stick Y");
        InvertRightYCheck.Content = LocalizationService.T("Invert Analog Kanan Y", "Invert Right Stick Y");
        SwapSticksCheck.Content = LocalizationService.T("Tukar Analog Kiri ↔ Kanan", "Swap Left ↔ Right Sticks");
        DeadzoneLeftLabel.Text = LocalizationService.T("Deadzone Analog Kiri", "Left Stick Deadzone");
        DeadzoneRightLabel.Text = LocalizationService.T("Deadzone Analog Kanan", "Right Stick Deadzone");
        ButtonMapTitleText.Text = LocalizationService.T("MAPPING TOMBOL (HP → XBOX)", "BUTTON MAPPING (PHONE → XBOX)");
    }

    private void BuildButtonMappingRows()
    {
        ButtonMappingPanel.Children.Clear();
        _buttonMapCombos.Clear();

        var targetOptions = new List<string> { "None" };
        targetOptions.AddRange(ControllerPreset.AllRemappableButtons.Select(b => b.ToString()));

        foreach (XboxButtonMask srcBtn in ControllerPreset.AllRemappableButtons)
        {
            var row = new Grid { Margin = new Thickness(0, 0, 0, 6) };
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(110) });
            row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });

            var label = new TextBlock
            {
                Text = FormatButtonLabel(srcBtn),
                FontSize = 12,
                Foreground = new SolidColorBrush(Color.FromRgb(209, 213, 219)),
                VerticalAlignment = VerticalAlignment.Center
            };
            Grid.SetColumn(label, 0);

            var combo = new ComboBox
            {
                ItemsSource = targetOptions,
                SelectedItem = srcBtn.ToString(),
                FontSize = 12,
                Padding = new Thickness(6, 4, 6, 4)
            };
            combo.SelectionChanged += (_, _) => ApplyEditorChangesToLiveHost();
            Grid.SetColumn(combo, 1);

            row.Children.Add(label);
            row.Children.Add(combo);
            ButtonMappingPanel.Children.Add(row);
            _buttonMapCombos[srcBtn] = combo;
        }
    }

    private static string FormatButtonLabel(XboxButtonMask btn) => btn switch
    {
        XboxButtonMask.LeftShoulder => "LB",
        XboxButtonMask.RightShoulder => "RB",
        XboxButtonMask.LeftThumb => "L3 (Left Stick)",
        XboxButtonMask.RightThumb => "R3 (Right Stick)",
        XboxButtonMask.Guide => "XBOX (Guide)",
        _ => btn.ToString()
    };

    private void ReloadPresetList()
    {
        if (_presetService is null) return;

        _suppressUiEvents = true;
        try
        {
            var presets = _presetService.GetPresets();
            PresetComboBox.ItemsSource = presets.Select(p => p.Name).ToList();
            PresetComboBox.SelectedItem = _presetService.ActivePresetName;
            DeletePresetButton.IsEnabled = !string.Equals(
                _presetService.ActivePresetName,
                "Default",
                StringComparison.OrdinalIgnoreCase);
        }
        finally
        {
            _suppressUiEvents = false;
        }
    }

    private void LoadPresetIntoEditor(ControllerPreset preset)
    {
        _suppressUiEvents = true;
        try
        {
            PresetNameBox.Text = preset.Name;
            InvertLeftYCheck.IsChecked = preset.InvertLeftY;
            InvertRightYCheck.IsChecked = preset.InvertRightY;
            SwapSticksCheck.IsChecked = preset.SwapSticks;
            DeadzoneLeftSlider.Value = preset.LeftDeadzonePercent;
            DeadzoneRightSlider.Value = preset.RightDeadzonePercent;
            DeadzoneLeftValue.Text = $"{preset.LeftDeadzonePercent}%";
            DeadzoneRightValue.Text = $"{preset.RightDeadzonePercent}%";

            foreach (var (srcBtn, combo) in _buttonMapCombos)
            {
                string target = preset.ButtonMap.TryGetValue(srcBtn.ToString(), out string? mapped)
                    ? mapped
                    : srcBtn.ToString();
                combo.SelectedItem = target;
            }
        }
        finally
        {
            _suppressUiEvents = false;
        }
    }

    private ControllerPreset ReadEditorAsPreset(string name)
    {
        var preset = new ControllerPreset
        {
            Name = name,
            InvertLeftY = InvertLeftYCheck.IsChecked == true,
            InvertRightY = InvertRightYCheck.IsChecked == true,
            SwapSticks = SwapSticksCheck.IsChecked == true,
            LeftDeadzonePercent = (int)DeadzoneLeftSlider.Value,
            RightDeadzonePercent = (int)DeadzoneRightSlider.Value
        };

        foreach (var (srcBtn, combo) in _buttonMapCombos)
        {
            string target = combo.SelectedItem as string ?? srcBtn.ToString();
            preset.ButtonMap[srcBtn.ToString()] = target;
        }

        return preset;
    }

    private void ApplyEditorChangesToLiveHost()
    {
        if (_suppressUiEvents || _presetService is null) return;

        string activeName = _presetService.ActivePresetName;
        var updated = ReadEditorAsPreset(activeName);
        _presetService.SavePreset(updated, setAsActive: true);
    }

    private void PresetComboBox_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_suppressUiEvents || _presetService is null) return;
        if (PresetComboBox.SelectedItem is not string name) return;

        _presetService.SelectPreset(name);
        LoadPresetIntoEditor(_presetService.GetActivePreset());
        DeletePresetButton.IsEnabled = !string.Equals(name, "Default", StringComparison.OrdinalIgnoreCase);
    }

    private void SavePresetButton_Click(object sender, RoutedEventArgs e)
    {
        if (_presetService is null) return;
        string name = PresetNameBox.Text.Trim();
        if (string.IsNullOrEmpty(name))
        {
            MessageBox.Show(
                LocalizationService.T("Masukkan nama preset terlebih dahulu.", "Please enter a preset name."),
                "MainPad",
                MessageBoxButton.OK,
                MessageBoxImage.Warning);
            return;
        }

        var preset = ReadEditorAsPreset(name);
        _presetService.SavePreset(preset, setAsActive: true);
        ReloadPresetList();
    }

    private void ResetPresetButton_Click(object sender, RoutedEventArgs e)
    {
        if (_presetService is null) return;
        var reset = ControllerPreset.CreateDefault();
        reset.Name = _presetService.ActivePresetName;
        _presetService.SavePreset(reset, setAsActive: true);
        LoadPresetIntoEditor(reset);
    }

    private void DeletePresetButton_Click(object sender, RoutedEventArgs e)
    {
        if (_presetService is null) return;
        string active = _presetService.ActivePresetName;
        if (_presetService.DeletePreset(active))
        {
            ReloadPresetList();
            LoadPresetIntoEditor(_presetService.GetActivePreset());
        }
    }

    private void ModifierChanged(object sender, RoutedEventArgs e) => ApplyEditorChangesToLiveHost();

    private void DeadzoneSlider_ValueChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (!IsLoaded) return;
        DeadzoneLeftValue.Text = $"{(int)DeadzoneLeftSlider.Value}%";
        DeadzoneRightValue.Text = $"{(int)DeadzoneRightSlider.Value}%";
        ApplyEditorChangesToLiveHost();
    }

    private void SlotRadio_Checked(object sender, RoutedEventArgs e)
    {
        if (!IsLoaded) return;
        _selectedSlot = sender == Slot2Radio ? 2
            : sender == Slot3Radio ? 3
            : sender == Slot4Radio ? 4
            : 1;
        RefreshControllerState();
    }

    private void SelectFirstConnectedSlotIfIdle()
    {
        if (_deviceManager is null) return;
        var devices = _deviceManager.GetConnectedDevices();
        if (devices.Any(d => d.PlayerSlot == _selectedSlot)) return;

        var first = devices.FirstOrDefault();
        if (first is null) return;

        _selectedSlot = first.PlayerSlot;
        Slot1Radio.IsChecked = _selectedSlot == 1;
        Slot2Radio.IsChecked = _selectedSlot == 2;
        Slot3Radio.IsChecked = _selectedSlot == 3;
        Slot4Radio.IsChecked = _selectedSlot == 4;
    }

    private void RefreshControllerState()
    {
        if (_deviceManager is null) return;

        ConnectedDevice? device = _deviceManager.GetConnectedDevices()
            .FirstOrDefault(d => d.PlayerSlot == _selectedSlot);

        if (device is null)
        {
            DeviceStatusText.Text = LocalizationService.T(
                $"Player {_selectedSlot}: belum ada perangkat terhubung",
                $"Player {_selectedSlot}: no device connected");
            RenderInput(default);
            return;
        }

        DeviceStatusText.Text = $"Player {device.PlayerSlot}: {device.DeviceName} ({device.TransportDisplay} • {device.IpAddress})";
        RenderInput(device.GetLastInput());
    }

    private void RenderInput(InputPacket input)
    {
        XboxButtonMask b = input.Buttons;

        LtBar.Value = input.LeftTrigger;
        RtBar.Value = input.RightTrigger;
        LtValueText.Text = input.LeftTrigger.ToString();
        RtValueText.Text = input.RightTrigger.ToString();

        LbBorder.Background = b.HasFlag(XboxButtonMask.LeftShoulder) ? ActiveBlue : IdleSurface;
        RbBorder.Background = b.HasFlag(XboxButtonMask.RightShoulder) ? ActiveBlue : IdleSurface;

        DPadUpBorder.Background = b.HasFlag(XboxButtonMask.DPadUp) ? ActiveBlue : IdleSurface;
        DPadDownBorder.Background = b.HasFlag(XboxButtonMask.DPadDown) ? ActiveBlue : IdleSurface;
        DPadLeftBorder.Background = b.HasFlag(XboxButtonMask.DPadLeft) ? ActiveBlue : IdleSurface;
        DPadRightBorder.Background = b.HasFlag(XboxButtonMask.DPadRight) ? ActiveBlue : IdleSurface;

        BackBorder.Background = b.HasFlag(XboxButtonMask.Back) ? ActiveBlue : IdleSurface;
        GuideBorder.Background = b.HasFlag(XboxButtonMask.Guide) ? ActiveGreen : IdleSurface;
        StartBorder.Background = b.HasFlag(XboxButtonMask.Start) ? ActiveBlue : IdleSurface;

        ABorder.Background = b.HasFlag(XboxButtonMask.A) ? ActiveGreen : IdleSurface;
        BBorder.Background = b.HasFlag(XboxButtonMask.B) ? ActiveRed : IdleSurface;
        XBorder.Background = b.HasFlag(XboxButtonMask.X) ? ActiveBlue : IdleSurface;
        YBorder.Background = b.HasFlag(XboxButtonMask.Y) ? ActiveYellow : IdleSurface;

        UpdateStick(LeftStickKnob, LeftStickRing, 108, 22, input.LeftStickX, input.LeftStickY, b.HasFlag(XboxButtonMask.LeftThumb));
        LeftStickText.Text = b.HasFlag(XboxButtonMask.LeftThumb)
            ? $"L (L3): {input.LeftStickX}, {input.LeftStickY}"
            : $"L: {input.LeftStickX}, {input.LeftStickY}";

        UpdateStick(RightStickKnob, RightStickRing, 100, 20, input.RightStickX, input.RightStickY, b.HasFlag(XboxButtonMask.RightThumb));
        RightStickText.Text = b.HasFlag(XboxButtonMask.RightThumb)
            ? $"R (R3): {input.RightStickX}, {input.RightStickY}"
            : $"R: {input.RightStickX}, {input.RightStickY}";

        ActiveButtonsText.Text = b == XboxButtonMask.None ? "Idle" : b.ToString();
    }

    private static void UpdateStick(
        Ellipse knob,
        Ellipse ring,
        double containerSize,
        double knobSize,
        short rawX,
        short rawY,
        bool isThumbPressed)
    {
        double center = (containerSize - knobSize) / 2.0;
        double maxOffset = center - 5.0;
        double nx = rawX / 32768.0;
        double ny = -rawY / 32768.0;

        Canvas.SetLeft(knob, center + nx * maxOffset);
        Canvas.SetTop(knob, center + ny * maxOffset);
        knob.Fill = isThumbPressed ? KnobPressed : KnobIdle;
        ring.Stroke = isThumbPressed ? RingPressed : RingIdle;
    }
}
