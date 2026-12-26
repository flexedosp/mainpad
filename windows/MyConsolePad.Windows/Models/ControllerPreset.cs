using MyConsolePad.Windows.Protocol;

namespace MyConsolePad.Windows.Models;

public sealed class ControllerPreset
{
    public string Name { get; set; } = "Default";
    public bool InvertLeftY { get; set; }
    public bool InvertRightY { get; set; }
    public bool SwapSticks { get; set; }
    public int LeftDeadzonePercent { get; set; }
    public int RightDeadzonePercent { get; set; }

    /// <summary>
    /// Maps incoming button name (XboxButtonMask enum name) to target output button name (or "None").
    /// </summary>
    public Dictionary<string, string> ButtonMap { get; set; } = new(StringComparer.OrdinalIgnoreCase);

    public ControllerPreset Clone(string? newName = null)
    {
        return new ControllerPreset
        {
            Name = newName ?? Name,
            InvertLeftY = InvertLeftY,
            InvertRightY = InvertRightY,
            SwapSticks = SwapSticks,
            LeftDeadzonePercent = LeftDeadzonePercent,
            RightDeadzonePercent = RightDeadzonePercent,
            ButtonMap = new Dictionary<string, string>(ButtonMap, StringComparer.OrdinalIgnoreCase)
        };
    }

    public static ControllerPreset CreateDefault()
    {
        var preset = new ControllerPreset { Name = "Default" };
        foreach (XboxButtonMask btn in AllRemappableButtons)
        {
            preset.ButtonMap[btn.ToString()] = btn.ToString();
        }
        return preset;
    }

    public static readonly XboxButtonMask[] AllRemappableButtons =
    [
        XboxButtonMask.A,
        XboxButtonMask.B,
        XboxButtonMask.X,
        XboxButtonMask.Y,
        XboxButtonMask.LeftShoulder,
        XboxButtonMask.RightShoulder,
        XboxButtonMask.DPadUp,
        XboxButtonMask.DPadDown,
        XboxButtonMask.DPadLeft,
        XboxButtonMask.DPadRight,
        XboxButtonMask.Back,
        XboxButtonMask.Start,
        XboxButtonMask.LeftThumb,
        XboxButtonMask.RightThumb,
        XboxButtonMask.Guide
    ];
}
