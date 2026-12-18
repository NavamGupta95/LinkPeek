using System.Drawing;
using System.Windows.Forms;

namespace LinkPeek.Platform.Tray;

/// <summary>
/// Hosts the Windows notification area (tray) icon and context menu using <see cref="NotifyIcon"/>.
/// </summary>
public sealed class TrayIconHost : IDisposable
{
    private readonly NotifyIcon _notifyIcon;
    private readonly ToolStripMenuItem _registerItem;
    private readonly Func<bool> _isRegistered;
    private bool _disposed;

    public TrayIconHost(
        Func<bool> isRegistered,
        Action onToggleRegistration,
        Action onOpenDefaultApps,
        Action onQuit)
    {
        _isRegistered = isRegistered ?? throw new ArgumentNullException(nameof(isRegistered));

        ContextMenuStrip menu = new();

        _registerItem = new ToolStripMenuItem();
        _registerItem.Click += (_, _) =>
        {
            onToggleRegistration();
            RefreshRegistrationText();
        };

        ToolStripMenuItem defaultAppsItem = new("Open Windows Default Apps");
        defaultAppsItem.Click += (_, _) => onOpenDefaultApps();

        ToolStripMenuItem quitItem = new("Quit LinkPeek");
        quitItem.Click += (_, _) => onQuit();

        menu.Items.Add(_registerItem);
        menu.Items.Add(defaultAppsItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(quitItem);
        menu.Opening += (_, _) => RefreshRegistrationText();

        _notifyIcon = new NotifyIcon
        {
            Text = "LinkPeek (InPrivate)",
            Icon = SystemIcons.Application,
            ContextMenuStrip = menu,
            Visible = true
        };

        RefreshRegistrationText();
    }

    public void ShowBalloon(string title, string message)
    {
        if (_disposed)
        {
            return;
        }

        _notifyIcon.ShowBalloonTip(3000, title, message, ToolTipIcon.Info);
    }

    private void RefreshRegistrationText()
    {
        _registerItem.Text = _isRegistered()
            ? "Unregister as default browser"
            : "Register as default browser";
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _notifyIcon.Visible = false;
        _notifyIcon.ContextMenuStrip?.Dispose();
        _notifyIcon.Dispose();
    }
}
