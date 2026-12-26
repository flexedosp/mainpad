using System.IO;
using System.Text.Json;
using MyConsolePad.Windows.Models;
using MyConsolePad.Windows.Protocol;

namespace MyConsolePad.Windows.Services;

public sealed class PresetStoreData
{
    public string ActivePresetName { get; set; } = "Default";
    public List<ControllerPreset> Presets { get; set; } = [];
}

public sealed class PresetService
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true
    };

    private readonly string _filePath;
    private readonly object _lock = new();
    private readonly List<ControllerPreset> _presets = [];
    private ControllerPreset _activePreset = ControllerPreset.CreateDefault();

    public PresetService(string? filePath = null)
    {
        _filePath = filePath ?? Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "MainPad",
            "presets.json");
        Load();
    }

    public IReadOnlyList<ControllerPreset> GetPresets()
    {
        lock (_lock)
        {
            return _presets.Select(p => p.Clone()).ToList();
        }
    }

    public ControllerPreset GetActivePreset()
    {
        lock (_lock)
        {
            return _activePreset.Clone();
        }
    }

    public string ActivePresetName
    {
        get
        {
            lock (_lock)
            {
                return _activePreset.Name;
            }
        }
    }

    public void SelectPreset(string name)
    {
        lock (_lock)
        {
            var found = _presets.FirstOrDefault(p =>
                string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase));
            if (found is null)
            {
                return;
            }

            _activePreset = found.Clone();
            SaveLocked();
        }
    }

    public void SavePreset(ControllerPreset preset, bool setAsActive = true)
    {
        string trimmedName = preset.Name.Trim();
        if (string.IsNullOrEmpty(trimmedName))
        {
            throw new ArgumentException("Nama preset tidak boleh kosong.", nameof(preset));
        }

        lock (_lock)
        {
            var copy = preset.Clone(trimmedName);
            int existingIndex = _presets.FindIndex(p =>
                string.Equals(p.Name, trimmedName, StringComparison.OrdinalIgnoreCase));
            if (existingIndex >= 0)
            {
                _presets[existingIndex] = copy;
            }
            else
            {
                _presets.Add(copy);
            }

            if (setAsActive)
            {
                _activePreset = copy.Clone();
            }

            SaveLocked();
        }
    }

    public bool DeletePreset(string name)
    {
        if (string.Equals(name, "Default", StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        lock (_lock)
        {
            int removed = _presets.RemoveAll(p =>
                string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase));
            if (removed == 0)
            {
                return false;
            }

            if (string.Equals(_activePreset.Name, name, StringComparison.OrdinalIgnoreCase))
            {
                _activePreset = _presets.First().Clone();
            }

            SaveLocked();
            return true;
        }
    }

    public InputPacket TransformInput(in InputPacket input)
    {
        ControllerPreset preset;
        lock (_lock)
        {
            preset = _activePreset;
        }

        return ApplyPreset(in input, preset);
    }

    public static InputPacket ApplyPreset(in InputPacket input, ControllerPreset preset)
    {
        XboxButtonMask mappedButtons = XboxButtonMask.None;
        foreach (XboxButtonMask srcBtn in ControllerPreset.AllRemappableButtons)
        {
            if (!input.Buttons.HasFlag(srcBtn))
            {
                continue;
            }

            if (preset.ButtonMap.TryGetValue(srcBtn.ToString(), out string? targetName) &&
                Enum.TryParse<XboxButtonMask>(targetName, ignoreCase: true, out var targetBtn))
            {
                mappedButtons |= targetBtn;
            }
            else if (!preset.ButtonMap.ContainsKey(srcBtn.ToString()))
            {
                mappedButtons |= srcBtn;
            }
        }

        short lx = input.LeftStickX;
        short ly = input.LeftStickY;
        short rx = input.RightStickX;
        short ry = input.RightStickY;

        if (preset.SwapSticks)
        {
            (lx, rx) = (rx, lx);
            (ly, ry) = (ry, ly);
        }

        if (preset.InvertLeftY)
        {
            ly = InvertAxis(ly);
        }
        if (preset.InvertRightY)
        {
            ry = InvertAxis(ry);
        }

        (lx, ly) = ApplyRadialDeadzone(lx, ly, preset.LeftDeadzonePercent);
        (rx, ry) = ApplyRadialDeadzone(rx, ry, preset.RightDeadzonePercent);

        return new InputPacket(
            input.SequenceNumber,
            mappedButtons,
            input.LeftTrigger,
            input.RightTrigger,
            lx,
            ly,
            rx,
            ry);
    }

    private static short InvertAxis(short value) =>
        value == short.MinValue ? short.MaxValue : (short)(-value);

    private static (short X, short Y) ApplyRadialDeadzone(short x, short y, int deadzonePercent)
    {
        if (deadzonePercent <= 0)
        {
            return (x, y);
        }

        double threshold = Math.Clamp(deadzonePercent, 0, 80) / 100.0 * 32767.0;
        double magnitude = Math.Sqrt((double)x * x + (double)y * y);
        if (magnitude < threshold)
        {
            return (0, 0);
        }

        return (x, y);
    }

    private void Load()
    {
        lock (_lock)
        {
            _presets.Clear();
            try
            {
                if (File.Exists(_filePath))
                {
                    string json = File.ReadAllText(_filePath);
                    var data = JsonSerializer.Deserialize<PresetStoreData>(json);
                    if (data?.Presets is not null)
                    {
                        foreach (var p in data.Presets)
                        {
                            if (!string.IsNullOrWhiteSpace(p.Name))
                            {
                                _presets.Add(p);
                            }
                        }
                    }

                    if (_presets.All(p => !string.Equals(p.Name, "Default", StringComparison.OrdinalIgnoreCase)))
                    {
                        _presets.Insert(0, ControllerPreset.CreateDefault());
                    }

                    var active = _presets.FirstOrDefault(p =>
                        string.Equals(p.Name, data?.ActivePresetName, StringComparison.OrdinalIgnoreCase))
                        ?? _presets[0];
                    _activePreset = active.Clone();
                    return;
                }
            }
            catch
            {
                // Fall back to default preset if file is corrupted.
            }

            _presets.Add(ControllerPreset.CreateDefault());
            _activePreset = _presets[0].Clone();
        }
    }

    private void SaveLocked()
    {
        try
        {
            string? dir = Path.GetDirectoryName(_filePath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            var data = new PresetStoreData
            {
                ActivePresetName = _activePreset.Name,
                Presets = _presets
            };
            File.WriteAllText(_filePath, JsonSerializer.Serialize(data, JsonOptions));
        }
        catch
        {
            // Best-effort persistence.
        }
    }
}
