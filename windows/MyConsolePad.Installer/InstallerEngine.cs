using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection;
using Microsoft.Win32;

namespace MyConsolePad.Installer;

public sealed record ExistingInstallInfo(bool IsInstalled, string? InstalledVersion, string InstallDir);

public static class InstallerEngine
{
    public const string AppVersion = "1.0.2";
    private const string UninstallSubKey = @"Software\Microsoft\Windows\CurrentVersion\Uninstall\MainPad";

    public static string GetInstallDirectory() =>
        Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "Programs",
            "MainPad");

    public static ExistingInstallInfo GetExistingInstallation()
    {
        string defaultDir = GetInstallDirectory();
        using var key = Registry.CurrentUser.OpenSubKey(UninstallSubKey);
        string? regDir = key?.GetValue("InstallLocation") as string;
        string? regVersion = key?.GetValue("DisplayVersion") as string;

        string dir = !string.IsNullOrWhiteSpace(regDir) ? regDir : defaultDir;
        string exePath = Path.Combine(dir, "Main Pad.exe");
        bool installed = File.Exists(exePath);

        return new ExistingInstallInfo(installed, regVersion ?? AppVersion, dir);
    }

    public static async Task<string> InstallAsync(
        bool createDesktopShortcut,
        bool addFirewallRule,
        IProgress<string>? progress = null)
    {
        string installDir = GetInstallDirectory();
        Directory.CreateDirectory(installDir);

        progress?.Report("Menghentikan MainPad yang sedang berjalan (jika ada)...");
        StopRunningMainPad();

        progress?.Report("Mengekstrak Main Pad.exe...");
        await ExtractPayloadAsync(installDir);

        string exePath = Path.Combine(installDir, "Main Pad.exe");
        string setupCopyPath = Path.Combine(installDir, "MainPadSetup.exe");
        string? currentExe = Environment.ProcessPath;
        if (!string.IsNullOrEmpty(currentExe) &&
            File.Exists(currentExe) &&
            !string.Equals(currentExe, setupCopyPath, StringComparison.OrdinalIgnoreCase))
        {
            File.Copy(currentExe, setupCopyPath, overwrite: true);
        }

        progress?.Report("Membuat shortcut Start Menu & Desktop...");
        string startMenuDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.StartMenu),
            "Programs",
            "MainPad");
        Directory.CreateDirectory(startMenuDir);
        CreateShortcut(Path.Combine(startMenuDir, "MainPad.lnk"), exePath, installDir);

        if (createDesktopShortcut)
        {
            string desktopDir = Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory);
            CreateShortcut(Path.Combine(desktopDir, "MainPad.lnk"), exePath, installDir);
        }

        progress?.Report("Mendaftarkan aplikasi ke Windows...");
        RegisterUninstallEntry(installDir, exePath, setupCopyPath);

        if (addFirewallRule)
        {
            progress?.Report("Membuka port Firewall UDP 39515 & 39516...");
            TryAddFirewallRule();
        }

        progress?.Report("Instalasi / Update selesai!");
        return exePath;
    }

    public static void UninstallExisting(IProgress<string>? progress = null)
    {
        progress?.Report("Menghentikan MainPad yang sedang berjalan...");
        StopRunningMainPad();

        string installDir = GetInstallDirectory();
        string desktopShortcut = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
            "MainPad.lnk");
        string startMenuDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.StartMenu),
            "Programs",
            "MainPad");

        progress?.Report("Menghapus shortcut dan registri...");
        if (File.Exists(desktopShortcut)) File.Delete(desktopShortcut);
        if (Directory.Exists(startMenuDir)) Directory.Delete(startMenuDir, true);

        Registry.CurrentUser.DeleteSubKeyTree(UninstallSubKey, throwOnMissingSubKey: false);

        progress?.Report("Menghapus file aplikasi...");
        string appExe = Path.Combine(installDir, "Main Pad.exe");
        if (File.Exists(appExe))
        {
            File.Delete(appExe);
        }

        progress?.Report("MainPad berhasil dihapus dari komputer Anda.");
    }

    private static void StopRunningMainPad()
    {
        foreach (var proc in Process.GetProcessesByName("Main Pad"))
        {
            try
            {
                proc.Kill(entireProcessTree: true);
                proc.WaitForExit(3000);
            }
            catch
            {
                // Ignore processes that already exited.
            }
            finally
            {
                proc.Dispose();
            }
        }
    }

    private static async Task ExtractPayloadAsync(string installDir)
    {
        var assembly = Assembly.GetExecutingAssembly();
        string? resourceName = assembly
            .GetManifestResourceNames()
            .FirstOrDefault(n => n.EndsWith("payload.zip", StringComparison.OrdinalIgnoreCase));

        if (resourceName is null)
        {
            throw new InvalidOperationException("Payload instalasi tidak ditemukan di dalam installer.");
        }

        await using Stream? stream = assembly.GetManifestResourceStream(resourceName);
        if (stream is null)
        {
            throw new InvalidOperationException("Gagal membaca stream payload.");
        }

        using var archive = new ZipArchive(stream, ZipArchiveMode.Read);
        foreach (var entry in archive.Entries)
        {
            if (string.IsNullOrEmpty(entry.Name)) continue;
            string dest = Path.Combine(installDir, entry.Name);
            await using var entryStream = entry.Open();
            await using var outStream = File.Create(dest);
            await entryStream.CopyToAsync(outStream);
        }
    }

    private static void CreateShortcut(string shortcutPath, string targetExe, string workingDir)
    {
        Type? shellType = Type.GetTypeFromProgID("WScript.Shell");
        if (shellType is null) return;

        dynamic? shell = Activator.CreateInstance(shellType);
        if (shell is null) return;

        dynamic shortcut = shell.CreateShortcut(shortcutPath);
        shortcut.TargetPath = targetExe;
        shortcut.WorkingDirectory = workingDir;
        shortcut.Description = "MainPad — Virtual Xbox 360 Controller";
        shortcut.IconLocation = targetExe;
        shortcut.Save();
    }

    private static void RegisterUninstallEntry(string installDir, string exePath, string setupCopyPath)
    {
        using var key = Registry.CurrentUser.CreateSubKey(UninstallSubKey);
        key.SetValue("DisplayName", "MainPad");
        key.SetValue("DisplayVersion", AppVersion);
        key.SetValue("Publisher", "Flex Bro");
        key.SetValue("DisplayIcon", exePath);
        key.SetValue("InstallLocation", installDir);
        key.SetValue("UninstallString", $"\"{setupCopyPath}\" --uninstall");
        key.SetValue("NoModify", 1, RegistryValueKind.DWord);
        key.SetValue("NoRepair", 1, RegistryValueKind.DWord);
    }

    private static void TryAddFirewallRule()
    {
        try
        {
            using var proc = Process.Start(new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = "/c netsh advfirewall firewall delete rule name=\"MainPad UDP\" >nul 2>&1 & netsh advfirewall firewall add rule name=\"MainPad UDP\" dir=in action=allow protocol=UDP localport=39515,39516 profile=any",
                UseShellExecute = true,
                Verb = "runas",
                WindowStyle = ProcessWindowStyle.Hidden
            });
            proc?.WaitForExit(10000);
        }
        catch
        {
            // User declined UAC or netsh failed; installation still succeeds.
        }
    }
}
