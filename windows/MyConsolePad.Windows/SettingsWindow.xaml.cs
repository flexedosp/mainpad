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
