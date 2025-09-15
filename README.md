NetDaemon Tray App Template
===========================

Portable Windows tray app that runs NetDaemon in-process and adds a simple UX for everyday control.

Features
--------

- Tray icon with context menu
- Start/Stop NetDaemon
- Status line with discovered app count
- Balloon notifications for errors and app messages
- “Open Logs Folder” shortcut
- Toggle “Start at logon” (Windows startup via HKCU Run)
- Preference: “Start NetDaemon on launch” (persisted per-user)
- Single-file, self-contained publish for portability

Project layout
--------------

- `src/NetDaemonTrayApp/NetDaemonTrayApp.csproj` — WinForms tray app
- `src/NetDaemonTrayApp/TrayAppContext.cs` — NotifyIcon + menu + autorun + status + logs
- `src/NetDaemonTrayApp/StartupManager.cs` — Registry autorun helper
- `src/NetDaemonTrayApp/NetDaemonManager.cs` — Hosts NetDaemon; start/stop; logging and events
- `src/NetDaemonTrayApp/Logging/SimpleFileLogger.cs` — Lightweight file logger
- `src/NetDaemonTrayApp/Services/TrayNotifier.cs` — DI service for tray balloon tips
- `src/NetDaemonTrayApp/UserSettings.cs` — Per-user preferences
- `src/NetDaemonTrayApp/appsettings.json` — NetDaemon + Home Assistant settings

Build and run (dev)
-------------------

1) Restore + build:

   - `dotnet build src/NetDaemonTrayApp/NetDaemonTrayApp.csproj -c Release`

2) Run:

   - `dotnet run --project src/NetDaemonTrayApp/NetDaemonTrayApp.csproj`

Publish as single portable EXE
------------------------------

Recommended publish (no trimming for WinForms):

- `dotnet publish src/NetDaemonTrayApp/NetDaemonTrayApp.csproj -c Release -r win-x64 -p:PublishSingleFile=true -p:SelfContained=true -p:PublishTrimmed=false`

Output is in:

- `src/NetDaemonTrayApp/bin/Release/net9.0-windows/win-x64/publish/NetDaemonTrayApp.exe`

Startup and launch preferences
------------------------------

System startup (Windows logon)
- The menu item “Start at logon” toggles a value under
  `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` with name `NetDaemonTrayApp`.
- The value points to the current executable path. If you move the EXE, toggle the option off/on to refresh the path.

App launch preference (start NetDaemon automatically)
- The menu item “Start NetDaemon on launch” controls whether the daemon starts when the tray app launches.
- This preference is stored per-user at:
  `%AppData%\NetDaemonTrayApp\user-settings.json`
  with key `AutoStartDaemon`.

Notes:
- “Start at logon” controls starting the tray app with Windows.
- “Start NetDaemon on launch” controls starting NetDaemon when the tray app starts.

NetDaemon integration
---------------------

NetDaemon is already hosted in-process via a Generic Host. Apps are discovered from the executing assembly using the `[NetDaemonApp]` attribute.

- Configure Home Assistant and NetDaemon via `src/NetDaemonTrayApp/appsettings.json` (Host, Port, Token, etc.).
- Add apps under `src/NetDaemonTrayApp/apps/*.cs` and annotate with `[NetDaemonApp]`.
- DI is available for `ILogger<T>`, `IHaContext`, and the tray notifier `ITrayNotifier`.

Example app
-----------

See `src/NetDaemonTrayApp/apps/demo.cs` for a basic sample using `ILogger`, `IHaContext`, and triggering tray notifications via `ITrayNotifier`.

Logs
----

- File logs are written to `<app folder>\logs\netdaemon-tray.log`.
- Use the tray menu “Open Logs Folder” to navigate to logs quickly.
- The log includes host startup, connection lifecycle, and app logs.

Notes
-----

- WinForms balloon tips may be suppressed by system settings or Focus Assist.
- If you publish with trimming (`PublishTrimmed=true`), test thoroughly — WinForms and reflection-heavy libraries may break.
- To sign the EXE or ship an icon, set `<ApplicationIcon>` in the `.csproj` and include an `.ico`.
- Stopping NetDaemon is cooperative; if it takes too long, the tray UI times out the wait to stay responsive.
