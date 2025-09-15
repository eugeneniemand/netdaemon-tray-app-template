using Microsoft.Extensions.Hosting;
using NetDaemon.AppModel;
using NetDaemon.Runtime;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using NetDaemonTrayApp.Logging;
using System.Reflection;
using NetDaemonTrayApp.Services;
using Microsoft.Extensions.DependencyInjection;

namespace NetDaemonTrayApp;

/// <summary>
/// Manages starting and stopping NetDaemon within this process.
/// Currently a lightweight placeholder with a background task.
/// Replace StartCoreAsync with a proper HostBuilder + AddNetDaemon when packages are added.
/// </summary>
internal sealed class NetDaemonManager
{
    private CancellationTokenSource? _cts;
    private Task? _runTask;
    private readonly object _gate = new();

    public bool IsRunning { get; private set; }
    public bool IsBusy { get; private set; }

    // Events for UI feedback
    public event Action<int>? AppsDiscovered;
    public event Action<string>? ErrorOccurred;
    public event Action<string, string, NotificationLevel>? NotificationRequested;

    public async Task StartAsync()
    {
        lock (_gate)
        {
            if (IsRunning || IsBusy) return;
            IsBusy = true;
            _cts = new CancellationTokenSource();
        }

        try
        {
            _runTask = StartCoreAsync(_cts.Token);
            IsRunning = true;
            await Task.CompletedTask;
        }
        finally
        {
            IsBusy = false;
        }
    }

    public async Task StopAsync()
    {
        CancellationTokenSource? cts;
        Task? runTask;
        lock (_gate)
        {
            if (!IsRunning || IsBusy)
                return;
            IsBusy = true;
            cts = _cts;
            runTask = _runTask;
            _cts = null;
            _runTask = null;
        }

        try
        {
            cts?.Cancel();
            if (runTask != null)
            {
                try
                {
                    // Await shutdown but do not block the UI indefinitely
                    var completed = await Task.WhenAny(runTask, Task.Delay(TimeSpan.FromSeconds(15))).ConfigureAwait(false);
                    if (completed != runTask)
                    {
                        // Timed out waiting for shutdown; allow UI to recover
                        // The background task may still finish later.
                    }
                    else
                    {
                        // Observe any exception
                        await runTask.ConfigureAwait(false);
                    }
                }
                catch
                {
                    // Swallow shutdown exceptions; we're stopping anyway
                }
            }
        }
        finally
        {
            IsRunning = false;
            IsBusy = false;
        }
    }

    private async Task StartCoreAsync(CancellationToken cancellationToken)
    {
        var logsDir = Path.Combine(AppContext.BaseDirectory, "logs");
        Directory.CreateDirectory(logsDir);
        var logFile = Path.Combine(logsDir, "netdaemon-tray.log");

        using var host = Host.CreateDefaultBuilder()
            .ConfigureAppConfiguration(cfg =>
            {
                cfg.AddJsonFile("appsettings.json", optional: true, reloadOnChange: true);
            })
            .UseNetDaemonAppSettings()
            .UseNetDaemonRuntime()
            .ConfigureLogging(logging =>
            {
                logging.ClearProviders();
                logging.AddSimpleFile(logFile, (level, category, message, ex) =>
                {
                    if (level >= LogLevel.Error)
                    {
                        try
                        {
                            var full = ex is null ? message : $"{message}: {ex.Message}";
                            ErrorOccurred?.Invoke($"{category}: {full}");
                        }
                        catch { }
                    }
                });
            })
            .ConfigureServices((ctx, services) =>
            {
                // Enable NetDaemon AppModel and load apps from this assembly
                services
                    .AddNetDaemonAppModel()
                    .AddAppsFromAssembly(Assembly.GetExecutingAssembly())
                    .AddSingleton<ITrayNotifier>(new TrayNotifier((title, message, level) =>
                    {
                        try { NotificationRequested?.Invoke(title, message, level); } catch { }
                    }));
            })
            .Build();

        // Notify UI about how many apps are present in this assembly
        try
        {
            var asm = Assembly.GetExecutingAssembly();
            var appCount = 0;
            foreach (var t in asm.GetTypes())
            {
                if (t.GetCustomAttribute<NetDaemonAppAttribute>() != null)
                    appCount++;
            }
            AppsDiscovered?.Invoke(appCount);
        }
        catch { }

        await host.StartAsync(cancellationToken).ConfigureAwait(false);
        try
        {
            // When our token is cancelled, request host shutdown
            using var _ = cancellationToken.Register(() => host.StopAsync(TimeSpan.FromSeconds(5)));
            // Wait for the host to shutdown (triggered by our registration or external signals)
            await host.WaitForShutdownAsync().ConfigureAwait(false);
        }
        finally
        {
            // Ensure the host is stopped before disposing
            try { await host.StopAsync(TimeSpan.FromSeconds(5)).ConfigureAwait(false); } catch { }
        }
    }
}
