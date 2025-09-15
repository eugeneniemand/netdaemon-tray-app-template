using System.Diagnostics;
using NetDaemonTrayApp.Services;

namespace NetDaemonTrayApp;

internal sealed class TrayAppContext : ApplicationContext
{
    private readonly NotifyIcon _notifyIcon;
    private readonly ToolStripMenuItem _autoStartItem;
    private readonly ToolStripMenuItem _daemonToggleItem;
    private readonly ToolStripMenuItem _statusItem;
    private readonly ToolStripMenuItem _daemonAutoStartItem;
    private readonly NetDaemonManager _daemonManager;
    private int _appCount = 0;
    private readonly System.Threading.SynchronizationContext _ui;

    public TrayAppContext()
    {
        _ui = System.Threading.SynchronizationContext.Current ?? new System.Threading.SynchronizationContext();

        _daemonManager = new NetDaemonManager();
        _daemonManager.AppsDiscovered += count =>
        {
            _ui.Post(_ =>
            {
                _appCount = count;
                UpdateDaemonMenu();
                ShowBalloonTip("NetDaemon", $"Loaded apps: {_appCount}", ToolTipIcon.Info);
            }, null);
        };
        _daemonManager.ErrorOccurred += message =>
        {
            _ui.Post(_ => ShowBalloonTip("NetDaemon error", message, ToolTipIcon.Error), null);
        };
        _daemonManager.NotificationRequested += (title, message, level) =>
        {
            _ui.Post(_ => ShowBalloonTip(title, message, level switch
            {
                NotificationLevel.Info => ToolTipIcon.Info,
                NotificationLevel.Warning => ToolTipIcon.Warning,
                NotificationLevel.Error => ToolTipIcon.Error,
                _ => ToolTipIcon.None
            }), null);
        };

        _autoStartItem = new ToolStripMenuItem("Start at logon")
        {
            Checked = StartupManager.IsEnabled(),
            CheckOnClick = true
        };
        _autoStartItem.CheckedChanged += (_, __) =>
        {
            try
            {
                if (_autoStartItem.Checked)
                    StartupManager.Enable();
                else
                    StartupManager.Disable();
            }
            catch (Exception ex)
            {
                _autoStartItem.Checked = !_autoStartItem.Checked;
                ShowBalloonTip("Startup", $"Failed to update startup: {ex.Message}", ToolTipIcon.Error);
            }
        };

        _daemonToggleItem = new ToolStripMenuItem("Start NetDaemon");
        _daemonToggleItem.Click += async (_, __) => await ToggleDaemonAsync();

        _statusItem = new ToolStripMenuItem("Status: Idle") { Enabled = false };

        _daemonAutoStartItem = new ToolStripMenuItem("Start NetDaemon on launch")
        {
            Checked = UserSettings.Current.AutoStartDaemon,
            CheckOnClick = true
        };
        _daemonAutoStartItem.CheckedChanged += async (_, __) =>
        {
            try
            {
                UserSettings.Current.AutoStartDaemon = _daemonAutoStartItem.Checked;
                UserSettings.Current.Save();
                if (_daemonAutoStartItem.Checked && !_daemonManager.IsRunning && !_daemonManager.IsBusy)
                {
                    ShowBalloonTip("NetDaemon", "Auto-starting...", ToolTipIcon.Info);
                    await _daemonManager.StartAsync();
                    UpdateDaemonMenu();
                }
            }
            catch (Exception ex)
            {
                _daemonAutoStartItem.Checked = !_daemonAutoStartItem.Checked;
                ShowBalloonTip("Preference", ex.Message, ToolTipIcon.Error);
            }
        };

        var openLogsItem = new ToolStripMenuItem("Open Logs Folder");
        openLogsItem.Click += (_, __) =>
        {
            try
            {
                var logsDir = Path.Combine(AppContext.BaseDirectory, "logs");
                if (!Directory.Exists(logsDir)) Directory.CreateDirectory(logsDir);
                Process.Start(new ProcessStartInfo
                {
                    FileName = logsDir,
                    UseShellExecute = true
                });
            }
            catch (Exception ex)
            {
                ShowBalloonTip("Logs", ex.Message, ToolTipIcon.Error);
            }
        };

        var exitItem = new ToolStripMenuItem("Exit");
        exitItem.Click += (_, __) => ExitThread();

        var contextMenu = new ContextMenuStrip();
        contextMenu.Items.Add(_daemonToggleItem);
        contextMenu.Items.Add(_statusItem);
        contextMenu.Items.Add(new ToolStripSeparator());
        contextMenu.Items.Add(_autoStartItem);
        contextMenu.Items.Add(_daemonAutoStartItem);
        contextMenu.Items.Add(openLogsItem);
        contextMenu.Items.Add(new ToolStripSeparator());
        contextMenu.Items.Add(exitItem);

        _notifyIcon = new NotifyIcon
        {
            Visible = true,
            Text = "NetDaemon Tray",
            ContextMenuStrip = contextMenu
        };
        SetTrayIcon();

        _notifyIcon.MouseClick += (_, e) =>
        {
            if (e.Button == MouseButtons.Left)
            {
                // Left click toggles context menu visibility
                // Show at cursor position
                _notifyIcon.ContextMenuStrip?.Show(Cursor.Position);
            }
        };

        UpdateDaemonMenu();

        // Auto-start daemon on launch if preference is enabled
        if (UserSettings.Current.AutoStartDaemon)
        {
            _ = _daemonManager.StartAsync();
        }
    }

    protected override void ExitThreadCore()
    {
        _notifyIcon.Visible = false;
        _notifyIcon.Dispose();
        _ = _daemonManager.StopAsync();
        base.ExitThreadCore();
    }

    private void UpdateDaemonMenu()
    {
        var running = _daemonManager.IsRunning;
        _daemonToggleItem.Text = running ? "Stop NetDaemon" : "Start NetDaemon";
        _daemonToggleItem.Enabled = !_daemonManager.IsBusy;
        _statusItem.Text = running ? $"Status: Running (apps: {_appCount})" : "Status: Stopped";
        try
        {
            _notifyIcon.Text = running ? $"NetDaemon Tray - Apps: {_appCount}" : "NetDaemon Tray - Stopped";
        }
        catch { }
    }

    private async Task ToggleDaemonAsync()
    {
        try
        {
            _daemonToggleItem.Enabled = false;
            if (_daemonManager.IsRunning)
            {
                ShowBalloonTip("NetDaemon", "Stopping...", ToolTipIcon.Info);
                await _daemonManager.StopAsync();
                ShowBalloonTip("NetDaemon", "Stopped", ToolTipIcon.Info);
            }
            else
            {
                ShowBalloonTip("NetDaemon", "Starting...", ToolTipIcon.Info);
                await _daemonManager.StartAsync();
                ShowBalloonTip("NetDaemon", "Running", ToolTipIcon.Info);
            }
        }
        catch (Exception ex)
        {
            ShowBalloonTip("NetDaemon", ex.Message, ToolTipIcon.Error);
        }
        finally
        {
            UpdateDaemonMenu();
        }
    }

    private void ShowBalloonTip(string title, string message, ToolTipIcon icon)
    {
        try
        {
            _notifyIcon.BalloonTipTitle = title;
            _notifyIcon.BalloonTipText = message;
            _notifyIcon.BalloonTipIcon = icon;
            _notifyIcon.ShowBalloonTip(3000);
        }
        catch
        {
            // Ignore balloon tip failures
        }
    }

    private void SetTrayIcon()
    {
        try
        {
            var icoPath = Path.Combine(AppContext.BaseDirectory, "Assets", "netdaemon.ico");
            if (File.Exists(icoPath))
            {
                _notifyIcon.Icon = new Icon(icoPath);
                return;
            }
        }
        catch { }

        _notifyIcon.Icon = SystemIcons.Application;
    }
}
