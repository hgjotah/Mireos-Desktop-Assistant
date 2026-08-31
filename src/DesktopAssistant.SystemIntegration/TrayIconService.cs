using System.IO;
using System.Windows.Forms;
using Microsoft.Extensions.Logging;

namespace DesktopAssistant.SystemIntegration;

/// <summary>
/// Manages the system tray icon with context menu.
/// Uses Windows Forms NotifyIcon for native tray support.
/// </summary>
public sealed class TrayIconService : IDisposable
{
    private readonly NotifyIcon _notifyIcon;
    private readonly ILogger<TrayIconService> _logger;
    private bool _disposed;

    public event EventHandler? ShowChatRequested;
    public event EventHandler? ToggleAvatarRequested;
    public event EventHandler? ToggleProactiveRequested;
    public event EventHandler? ExitRequested;

    public TrayIconService(ILogger<TrayIconService> logger)
    {
        _logger = logger;

        _notifyIcon = new NotifyIcon
        {
            Text = "Mireos — Asistente de Escritorio",
            Visible = false,
        };

        // Try to load icon, fallback to system icon
        try
        {
            var iconPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Resources", "mireos_tray.ico");
            if (File.Exists(iconPath))
            {
                _notifyIcon.Icon = new System.Drawing.Icon(iconPath);
            }
            else
            {
                _notifyIcon.Icon = System.Drawing.SystemIcons.Application;
            }
        }
        catch
        {
            _notifyIcon.Icon = System.Drawing.SystemIcons.Application;
        }

        BuildContextMenu();

        _notifyIcon.DoubleClick += (_, _) => ShowChatRequested?.Invoke(this, EventArgs.Empty);
    }

    private void BuildContextMenu()
    {
        var menu = new ContextMenuStrip();

        var showChat = new ToolStripMenuItem("💬 Abrir chat");
        showChat.Click += (_, _) => ShowChatRequested?.Invoke(this, EventArgs.Empty);
        menu.Items.Add(showChat);

        menu.Items.Add(new ToolStripSeparator());

        var toggleAvatar = new ToolStripMenuItem("👾 Mostrar/ocultar avatar");
        toggleAvatar.Click += (_, _) => ToggleAvatarRequested?.Invoke(this, EventArgs.Empty);
        menu.Items.Add(toggleAvatar);

        var toggleProactive = new ToolStripMenuItem("🔔 Modo proactivo on/off");
        toggleProactive.Click += (_, _) => ToggleProactiveRequested?.Invoke(this, EventArgs.Empty);
        menu.Items.Add(toggleProactive);

        menu.Items.Add(new ToolStripSeparator());

        var exit = new ToolStripMenuItem("❌ Salir de Mireos");
        exit.Click += (_, _) => ExitRequested?.Invoke(this, EventArgs.Empty);
        menu.Items.Add(exit);

        _notifyIcon.ContextMenuStrip = menu;
    }

    public void Show()
    {
        _notifyIcon.Visible = true;
        _logger.LogInformation("Icono de bandeja mostrado");
    }

    public void Hide()
    {
        _notifyIcon.Visible = false;
    }

    public void ShowBalloon(string title, string text, ToolTipIcon icon = ToolTipIcon.Info, int timeoutMs = 3000)
    {
        _notifyIcon.ShowBalloonTip(timeoutMs, title, text, icon);
    }

    public void Dispose()
    {
        if (!_disposed)
        {
            _notifyIcon.Visible = false;
            _notifyIcon.Dispose();
            _disposed = true;
        }
    }
}
