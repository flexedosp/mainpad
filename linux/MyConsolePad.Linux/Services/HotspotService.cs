using System.Diagnostics;

namespace MyConsolePad.Linux.Services;

public static class LinuxHotspotService
{
    public static async Task<string> StartHotspotAsync(string? password = null)
    {
        if (!OperatingSystem.IsLinux())
        {
            return "Hotspot nmcli hanya tersedia di Linux.";
        }

        string ssid = $"MainPad-{Environment.MachineName}";
        if (ssid.Length > 32)
        {
            ssid = ssid[..32];
        }

        string pass = string.IsNullOrWhiteSpace(password) ? "mainpad123" : password;
        var psi = new ProcessStartInfo
        {
            FileName = "nmcli",
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            UseShellExecute = false
        };
        psi.ArgumentList.Add("device");
        psi.ArgumentList.Add("wifi");
        psi.ArgumentList.Add("hotspot");
        psi.ArgumentList.Add("ssid");
        psi.ArgumentList.Add(ssid);
        psi.ArgumentList.Add("password");
        psi.ArgumentList.Add(pass);

        try
        {
            using var process = Process.Start(psi);
            if (process is null)
            {
                return "Gagal menjalankan nmcli.";
            }

            string output = await process.StandardOutput.ReadToEndAsync();
            string error = await process.StandardError.ReadToEndAsync();
            await process.WaitForExitAsync();

            return process.ExitCode == 0
                ? $"Hotspot aktif: SSID={ssid}, Password={pass}"
                : $"Gagal menyalakan hotspot: {(string.IsNullOrWhiteSpace(error) ? output : error).Trim()}";
        }
        catch (Exception ex)
        {
            return $"nmcli tidak ditemukan atau gagal dijalankan: {ex.Message}";
        }
    }
}
