using System.Diagnostics;
using System.Windows;
using System.Windows.Media;

namespace MyConsolePad.Installer;

public partial class InstallerWindow : Window
{
    public InstallerWindow()
    {
        InitializeComponent();
        RefreshInstallState();
    }

    private void RefreshInstallState()
    {
        var existing = InstallerEngine.GetExistingInstallation();
        InstallPathText.Text = existing.InstallDir;

        if (existing.IsInstalled)
        {
            StatusText.Text = $"MainPad (v{existing.InstalledVersion}) sudah terpasang. Pilih Update / Reinstall atau Uninstall.";
            StatusText.Foreground = new SolidColorBrush(Color.FromRgb(96, 165, 250));
            InstallButton.Content = "Update / Reinstall";
            UninstallButton.Visibility = Visibility.Visible;
        }
        else
        {
            StatusText.Text = "Siap untuk menginstall MainPad ke komputer Anda.";
            StatusText.Foreground = new SolidColorBrush(Color.FromRgb(156, 163, 175));
            InstallButton.Content = "Install Sekarang";
            UninstallButton.Visibility = Visibility.Collapsed;
        }
    }

    private async void InstallButton_Click(object sender, RoutedEventArgs e)
    {
        SetBusy(true);

        var progress = new Progress<string>(msg => StatusText.Text = msg);
        try
        {
            string exePath = await InstallerEngine.InstallAsync(
                DesktopShortcutCheck.IsChecked == true,
                FirewallCheck.IsChecked == true,
                progress);

            InstallProgress.IsIndeterminate = false;
            InstallProgress.Value = 100;

            if (LaunchAfterCheck.IsChecked == true)
            {
                Process.Start(new ProcessStartInfo
                {
                    FileName = exePath,
                    UseShellExecute = true
                });
            }

            Close();
        }
        catch (Exception ex)
        {
            InstallProgress.IsIndeterminate = false;
            StatusText.Text = $"Instalasi gagal: {ex.Message}";
            SetBusy(false);
        }
    }

    private void UninstallButton_Click(object sender, RoutedEventArgs e)
    {
        var confirm = MessageBox.Show(
            "Hapus MainPad dari komputer Anda?",
            "Konfirmasi Uninstall",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);

        if (confirm != MessageBoxResult.Yes)
        {
            return;
        }

        SetBusy(true);
        var progress = new Progress<string>(msg => StatusText.Text = msg);
        try
        {
            InstallerEngine.UninstallExisting(progress);
            InstallProgress.IsIndeterminate = false;
            InstallProgress.Value = 0;
            RefreshInstallState();
        }
        catch (Exception ex)
        {
            InstallProgress.IsIndeterminate = false;
            StatusText.Text = $"Gagal uninstall: {ex.Message}";
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void SetBusy(bool busy)
    {
        InstallButton.IsEnabled = !busy;
        UninstallButton.IsEnabled = !busy;
        CancelButton.IsEnabled = !busy;
        InstallProgress.IsIndeterminate = busy;
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
