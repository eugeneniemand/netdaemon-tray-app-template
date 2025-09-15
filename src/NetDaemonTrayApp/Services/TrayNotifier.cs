using System;

namespace NetDaemonTrayApp.Services;

public enum NotificationLevel
{
    Info,
    Warning,
    Error
}

public interface ITrayNotifier
{
    void Show(string title, string message, NotificationLevel level = NotificationLevel.Info);
}

internal sealed class TrayNotifier : ITrayNotifier
{
    private readonly Action<string, string, NotificationLevel> _send;
    public TrayNotifier(Action<string, string, NotificationLevel> send) => _send = send;
    public void Show(string title, string message, NotificationLevel level = NotificationLevel.Info) => _send(title, message, level);
}

