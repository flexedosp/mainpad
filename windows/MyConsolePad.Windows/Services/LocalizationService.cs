using System.IO;
using System.Text.Json;

namespace MyConsolePad.Windows.Services;

public static class LocalizationService
{
    private sealed record AppSettings(string Language);

    private static readonly string SettingsFilePath = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "MainPad",
        "settings.json");

    public static string CurrentLanguage { get; private set; } = LoadSavedLanguage();

    public static void SetLanguage(string lang)
    {
        CurrentLanguage = lang == "en" ? "en" : "id";
        try
        {
            string? dir = Path.GetDirectoryName(SettingsFilePath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            string json = JsonSerializer.Serialize(new AppSettings(CurrentLanguage));
            File.WriteAllText(SettingsFilePath, json);
        }
        catch
        {
            // Ignore settings persistence failures.
        }
    }

    public static string T(string idText, string enText) =>
        CurrentLanguage == "en" ? enText : idText;

    private static string LoadSavedLanguage()
    {
        try
        {
            if (File.Exists(SettingsFilePath))
            {
                var parsed = JsonSerializer.Deserialize<AppSettings>(File.ReadAllText(SettingsFilePath));
                if (parsed?.Language is "en" or "id")
                {
                    return parsed.Language;
                }
            }
        }
        catch
        {
            // Fallback to Indonesian.
        }

        return "id";
    }
}
