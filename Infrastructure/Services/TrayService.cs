using System.Windows.Forms;

namespace PriceMonitor.Infrastructure.Services;

public class TrayService : IDisposable
{
    private readonly NotifyIcon _notifyIcon;
    private readonly System.Windows.Application _app;
    private Action? _showAction;

    public TrayService(System.Windows.Application app)
    {
        _app = app;
        var iconPath = System.IO.Path.Combine(
            System.IO.Path.GetDirectoryName(
                System.Reflection.Assembly.GetExecutingAssembly().Location)!,
            "app.ico");
        _notifyIcon = new NotifyIcon
        {
            Icon = System.IO.File.Exists(iconPath)
                ? new System.Drawing.Icon(iconPath)
                : System.Drawing.Icon.ExtractAssociatedIcon(
                    System.Reflection.Assembly.GetExecutingAssembly().Location)!,
            Text = "Price Monitor",
            Visible = true
        };

        _notifyIcon.Click += (_, _) => _showAction?.Invoke();

        var contextMenu = new ContextMenuStrip();
        contextMenu.Items.Add("Показать", null, (_, _) => _showAction?.Invoke());
        contextMenu.Items.Add("Выход", null, (_, _) => _app.Shutdown());
        _notifyIcon.ContextMenuStrip = contextMenu;
    }

    public void SetShowAction(Action action) => _showAction = action;

    public void ShowNotification(string title, string text, int timeoutMs = 5000)
    {
        _notifyIcon.ShowBalloonTip(timeoutMs, title, text,
            ToolTipIcon.Info);
    }

    public void Dispose()
    {
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
    }
}
