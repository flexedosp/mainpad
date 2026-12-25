using System.Diagnostics;
using System.IO;
using System.Windows;
using Microsoft.Win32;

namespace MyConsolePad.Installer;

public partial class App : Application
{
    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        if (e.Args.Contains("--uninstall", StringComparer.OrdinalIgnoreCase))
        {
            RunUninstall();
            Shutdown();
            return;
        }

        var window = new InstallerWindow();
        window.Show();
    }

    private static void RunUninstall()
    {
        var confirm = MessageBox.Show(
            "Hapus MainPad dari komputer Anda?",
            "Uninstall MainPad",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (confirm != MessageBoxResult.Yes)
        {
            return;
        }

        try
        {
            string installDir = InstallerEngine.GetInstallDirectory();
            string desktopShortcut = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory),
                "MainPad.lnk");
            string startMenuDir = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.StartMenu),
                "Programs",
                "MainPad");

            if (File.Exists(desktopShortcut)) File.Delete(desktopShortcut);
            if (Directory.Exists(startMenuDir)) Directory.Delete(startMenuDir, true);

            Registry.CurrentUser.DeleteSubKeyTree(
                @"Software\Microsoft\Windows\CurrentVersion\Uninstall\MainPad",
                throwOnMissingSubKey: false);

            // Schedule folder cleanup after this process exits.
            Process.Start(new ProcessStartInfo
            {
                FileName = "cmd.exe",
                Arguments = $"/c timeout /t 2 /nobreak >nul & rmdir /s /q \"{installDir}\"",
                CreateNoWindow = true,
                UseShellExecute = false
            });

            MessageBox.Show("MainPad berhasil dihapus.", "Uninstall Selesai", MessageBoxButton.OK, MessageBoxImage.Information);
        }
        catch (Exception ex)
        {
            MessageBox.Show($"Gagal uninstall: {ex.Message}", "Error", MessageBoxButton.OK, MessageBoxImage.Error);
        }
    }
}
