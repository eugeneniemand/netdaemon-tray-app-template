NetDaemon Tray App Template
===========================

Portable Windows tray app template for running NetDaemon with:

- Tray icon with context menu
- Toggle ‘Start at logon’ (HKCU Run key)
- Start/Stop NetDaemon placeholder
- Single-file, self-contained publish for portability

Project layout
--------------

- `src/NetDaemonTrayApp/NetDaemonTrayApp.csproj` — WinForms tray app
- `src/NetDaemonTrayApp/TrayAppContext.cs` — NotifyIcon + menu + autorun
- `src/NetDaemonTrayApp/StartupManager.cs` — Registry autorun helper
- `src/NetDaemonTrayApp/NetDaemonManager.cs` — Start/Stop placeholder; hook NetDaemon here
- `src/NetDaemonTrayApp/appsettings.json` — Placeholder config for NetDaemon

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

- `src/NetDaemonTrayApp/bin/Release/net8.0-windows/win-x64/publish/NetDaemonTrayApp.exe`

Autorun behavior
----------------

- The menu item “Start at logon” toggles a value under:
  `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` with name `NetDaemonTrayApp`.
- The value points to the current executable path, so it’s portable: move the EXE and toggle again to update the path.

Integrating NetDaemon
---------------------

This template ships with a lightweight placeholder loop so it can build without NuGet dependencies when offline. To run NetDaemon inside the tray app:

1) Add package references in `src/NetDaemonTrayApp/NetDaemonTrayApp.csproj` (uncomment or set versions):

   - `NetDaemon.Runtime`
   - `NetDaemon.Extensions.Hosting`
   - `Microsoft.Extensions.Hosting`
   - `Microsoft.Extensions.Logging.Console` (optional)

2) Replace `StartCoreAsync` in `NetDaemonManager.cs` with a Generic Host that adds NetDaemon, for example:

   ```csharp
   using Microsoft.Extensions.Hosting;
   using Microsoft.Extensions.Configuration;
   using Microsoft.Extensions.DependencyInjection;
   using Microsoft.Extensions.Logging;
   using NetDaemon.Extensions.Hosting;

   private async Task StartCoreAsync(CancellationToken cancellationToken)
   {
       using var host = Host.CreateDefaultBuilder()
           .ConfigureAppConfiguration(cfg =>
           {
               cfg.AddJsonFile("appsettings.json", optional: true, reloadOnChange: true);
           })
           .ConfigureLogging(logging => logging.AddConsole())
           .ConfigureServices((ctx, services) =>
           {
               services.AddNetDaemon();
           })
           .Build();

       await host.StartAsync(cancellationToken);
       try
       {
           await host.WaitForShutdownAsync(cancellationToken);
       }
       finally
       {
           await host.StopAsync(TimeSpan.FromSeconds(5));
       }
   }
   ```

3) Configure your Home Assistant connection and NetDaemon settings in `appsettings.json` or environment variables.

Notes
-----

- WinForms balloon tips may be suppressed by some Windows settings.
- If you publish `PublishTrimmed=true`, test thoroughly — WinForms and reflection-heavy libraries may break.
- To sign the EXE or ship an icon, set `<ApplicationIcon>` in the `.csproj` and include an `.ico`.

