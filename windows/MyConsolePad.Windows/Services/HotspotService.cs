using Windows.Networking.Connectivity;
using Windows.Networking.NetworkOperators;

namespace MyConsolePad.Windows.Services;

public sealed record HotspotState(
    bool IsOn,
    string StatusText,
    string? Ssid = null,
    string? Passphrase = null);

public sealed class HotspotService
{
    public HotspotState GetCurrentState()
    {
        try
        {
            var manager = TryGetTetheringManager();
            if (manager is null)
            {
                return new HotspotState(false, "Tidak ada profil jaringan untuk Mobile Hotspot.");
            }

            bool isOn = manager.TetheringOperationalState == TetheringOperationalState.On;
            var config = manager.GetCurrentAccessPointConfiguration();
            return new HotspotState(
                isOn,
                isOn ? $"Hotspot Aktif: {config.Ssid}  (Pass: {config.Passphrase})" : "Hotspot mati.",
                config.Ssid,
                config.Passphrase);
        }
        catch (Exception ex)
        {
            return new HotspotState(false, $"Hotspot tidak tersedia: {ex.Message}");
        }
    }

    public async Task<HotspotState> ToggleAsync()
    {
        try
        {
            var manager = TryGetTetheringManager();
            if (manager is null)
            {
                return new HotspotState(
                    false,
                    "Tidak ada profil jaringan/Wi-Fi untuk menyalakan Hotspot.");
            }

            if (manager.TetheringOperationalState == TetheringOperationalState.On)
            {
                await manager.StopTetheringAsync();
                return new HotspotState(false, "Hotspot dimatikan.");
            }

            var config = manager.GetCurrentAccessPointConfiguration();
            if (string.IsNullOrWhiteSpace(config.Ssid) ||
                !config.Ssid.StartsWith("MainPad-", StringComparison.OrdinalIgnoreCase))
            {
                string rawName = $"MainPad-{Environment.MachineName}";
                config.Ssid = rawName.Length > 32 ? rawName[..32] : rawName;
                await manager.ConfigureAccessPointAsync(config);
            }

            var result = await manager.StartTetheringAsync();
            if (result.Status != TetheringOperationStatus.Success)
            {
                return new HotspotState(false, $"Gagal menyalakan Hotspot ({result.Status}).");
            }

            config = manager.GetCurrentAccessPointConfiguration();
            return new HotspotState(
                true,
                $"Hotspot Aktif: {config.Ssid}  (Pass: {config.Passphrase})",
                config.Ssid,
                config.Passphrase);
        }
        catch (Exception ex)
        {
            return new HotspotState(false, $"Error Hotspot: {ex.Message}");
        }
    }

    private static NetworkOperatorTetheringManager? TryGetTetheringManager()
    {
        var profile = NetworkInformation.GetInternetConnectionProfile()
                      ?? NetworkInformation.GetConnectionProfiles().FirstOrDefault();
        if (profile is null)
        {
            return null;
        }

        return NetworkOperatorTetheringManager.CreateFromConnectionProfile(profile);
    }
}
