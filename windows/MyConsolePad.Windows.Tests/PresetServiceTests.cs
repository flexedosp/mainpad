using System.IO;
using MyConsolePad.Windows.Models;
using MyConsolePad.Windows.Protocol;
using MyConsolePad.Windows.Services;

namespace MyConsolePad.Windows.Tests;

public class PresetServiceTests
{
    [Fact]
    public void ApplyPreset_RemapsButtons_InvertsY_SwapsSticks_AndAppliesDeadzone()
    {
        var preset = ControllerPreset.CreateDefault();
        preset.Name = "Custom FPS";
        preset.ButtonMap["A"] = "B";
        preset.ButtonMap["X"] = "None";
        preset.InvertLeftY = true;
        preset.SwapSticks = true;
        preset.LeftDeadzonePercent = 20;

        var raw = new InputPacket(
            SequenceNumber: 1,
            Buttons: XboxButtonMask.A | XboxButtonMask.X,
            LeftTrigger: 100,
            RightTrigger: 200,
            LeftStickX: 10000,
            LeftStickY: 20000,
            RightStickX: 1000,
            RightStickY: 15000);

        var mapped = PresetService.ApplyPreset(in raw, preset);

        Assert.Equal(XboxButtonMask.B, mapped.Buttons);
        // After SwapSticks, LeftStick gets RightStick (1000, 15000), then InvertLeftY flips 15000 -> -15000.
        Assert.Equal((short)1000, mapped.LeftStickX);
        Assert.Equal((short)-15000, mapped.LeftStickY);
        Assert.Equal((short)10000, mapped.RightStickX);
        Assert.Equal((short)20000, mapped.RightStickY);

        // Deadzone 20% (~6553) zeroes small stick deflection.
        var smallRaw = new InputPacket(2, XboxButtonMask.None, 0, 0, 0, 0, 500, 500);
        var smallMapped = PresetService.ApplyPreset(in smallRaw, preset);
        Assert.Equal((short)0, smallMapped.LeftStickX);
        Assert.Equal((short)0, smallMapped.LeftStickY);
    }

    [Fact]
    public void SaveLoadAndDelete_PersistsMultiplePresetsToDisk()
    {
        string tempFile = Path.Combine(Path.GetTempPath(), $"mainpad_presets_{Guid.NewGuid():N}.json");
        try
        {
            var svc1 = new PresetService(tempFile);
            var p1 = ControllerPreset.CreateDefault();
            p1.Name = "Roblox";
            p1.InvertRightY = true;
            svc1.SavePreset(p1);

            var p2 = ControllerPreset.CreateDefault();
            p2.Name = "Fighting";
            p2.ButtonMap["A"] = "Y";
            svc1.SavePreset(p2);

            var svc2 = new PresetService(tempFile);
            var loaded = svc2.GetPresets();
            Assert.Equal(3, loaded.Count); // Default + Roblox + Fighting
            Assert.Equal("Fighting", svc2.ActivePresetName);

            Assert.False(svc2.DeletePreset("Default"));
            Assert.True(svc2.DeletePreset("Fighting"));
            Assert.Equal("Default", svc2.ActivePresetName);
        }
        finally
        {
            if (File.Exists(tempFile))
            {
                File.Delete(tempFile);
            }
        }
    }
}
