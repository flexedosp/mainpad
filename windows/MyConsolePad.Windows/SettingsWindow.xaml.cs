using System.Diagnostics;
using System.Windows;
using MyConsolePad.Windows.Services;

namespace MyConsolePad.Windows;

public partial class SettingsWindow : Window
{
    public SettingsWindow()
    {
        InitializeComponent();

        if (LocalizationService.CurrentLanguage == "en")
        {
            RadioEn.IsChecked = true;
        }
        else
        {
            RadioId.IsChecked = true;
        }

        Title = LocalizationService.T("Pengaturan — MainPad", "Settings — MainPad");
        TitleText.Text = LocalizationService.T("Pengaturan", "Settings");
        SubtitleText.Text = LocalizationService.T(
            "Atur bahasa serta lihat panduan gamepad dan info aplikasi.",
            "Configure language, preview the mobile gamepad, and view app info.");
        InfoLabel.Text = LocalizationService.T("TAMPILAN & INFORMASI", "PREVIEW & INFO");
        PreviewGamepadButton.Content = LocalizationService.T("Gambaran Gamepad", "Gamepad Preview");
        AboutButton.Content = LocalizationService.T("Tentang MainPad", "About MainPad");
        LicenseButton.Content = LocalizationService.T("Lisensi MIT", "MIT License");
        FirewallButton.Content = LocalizationService.T(
            "Buka Firewall (1x Admin untuk UDP 39515–39516)",
            "Allow Firewall (1x Admin for UDP 39515–39516)");
        CancelButton.Content = LocalizationService.T("Batal", "Cancel");
        SaveButton.Content = LocalizationService.T("Simpan", "Save");
    }

    private void PreviewGamepadButton_Click(object sender, RoutedEventArgs e)
    {
        var preview = new GamepadPreviewWindow { Owner = this };
        preview.ShowDialog();
    }

    private void AboutButton_Click(object sender, RoutedEventArgs e)
    {
        var about = new AboutWindow { Owner = this };
        about.ShowDialog();
    }

    private void LicenseButton_Click(object sender, RoutedEventArgs e)
    {
        var license = new LicenseWindow { Owner = this };
        license.ShowDialog();
    }

    private void FirewallButton_Click(object sender, RoutedEventArgs e)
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

            bool ok = proc is not null && proc.ExitCode == 0;
            System.Windows.MessageBox.Show(
                ok
                    ? LocalizationService.T(
                        "Aturan Windows Firewall untuk UDP 39515–39516 (Private & Public) berhasil dibuka permanen!",
                        "Windows Firewall rule for UDP 39515–39516 (Private & Public) has been permanently enabled!")
                    : LocalizationService.T(
                        "Gagal menambahkan aturan Firewall.",
                        "Failed to add Firewall rule."),
                "MainPad Firewall",
                MessageBoxButton.OK,
                ok ? MessageBoxImage.Information : MessageBoxImage.Warning);
        }
        catch
        {
            // User cancelled UAC prompt.
        }
    }

    private void SaveButton_Click(object sender, RoutedEventArgs e)
    {
        LocalizationService.SetLanguage(RadioEn.IsChecked == true ? "en" : "id");
        DialogResult = true;
        Close();
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogResult = false;
        Close();
    }
}
