using System.Drawing;
using System.Windows.Forms;
using WpfApplication = System.Windows.Application;

namespace MyConsolePad.Windows.Services;

public sealed class TrayIconService : IDisposable
{
    private readonly NotifyIcon _notifyIcon;
    private bool _hasShownMinimizeTip;

    public event Action? OpenRequested;
    public event Action? QuitRequested;

    public TrayIconService()
    {
        var menu = new ContextMenuStrip();
        menu.Items.Add("Buka MainPad", null, (_, _) => OpenRequested?.Invoke());
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add("Quit", null, (_, _) => QuitRequested?.Invoke());

        _notifyIcon = new NotifyIcon
        {
            Text = "MainPad — Virtual Xbox Controller",
            Icon = LoadAppIcon(),
            ContextMenuStrip = menu,
            Visible = true
        };

        _notifyIcon.DoubleClick += (_, _) => OpenRequested?.Invoke();
    }

    public void ShowRunningInBackgroundHint()
    {
        if (_hasShownMinimizeTip)
        {
            return;
        }

        _hasShownMinimizeTip = true;
        _notifyIcon.ShowBalloonTip(
            2000,
            "MainPad berjalan di latar belakang",
            "Klik ikon di taskbar tray untuk membuka kembali atau pilih Quit untuk keluar.",
            ToolTipIcon.Info);
    }

    private static Icon LoadAppIcon()
    {
        try
        {
            var streamInfo = WpfApplication.GetResourceStream(new Uri("pack://application:,,,/Assets/app.ico"));
            if (streamInfo is not null)
            {
                using var stream = streamInfo.Stream;
                return new Icon(stream);
            }
        }
        catch
        {
            // Fallback to system icon if resource load fails.
        }

        return SystemIcons.Application;
    }

    public void Dispose()
    {
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
    }
}
