using System.Windows;

namespace MyConsolePad.Windows;

public partial class GamepadPreviewWindow : Window
{
    public GamepadPreviewWindow()
    {
        InitializeComponent();
    }

    private void CloseButton_Click(object sender, RoutedEventArgs e)
    {
        Close();
    }
}
