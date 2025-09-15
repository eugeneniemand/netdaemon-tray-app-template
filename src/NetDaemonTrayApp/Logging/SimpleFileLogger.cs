using System.Collections.Concurrent;
using System.Diagnostics;
using System.Text;
using Microsoft.Extensions.Logging;

namespace NetDaemonTrayApp.Logging;

internal sealed class SimpleFileLoggerProvider : ILoggerProvider
{
    private readonly BlockingCollection<string> _queue = new(new ConcurrentQueue<string>());
    private readonly Task _writerTask;
    private readonly CancellationTokenSource _cts = new();
    private readonly string _filePath;
    private readonly Action<LogLevel, string, string, Exception?>? _onLog;

    public SimpleFileLoggerProvider(string filePath, Action<LogLevel, string, string, Exception?>? onLog = null)
    {
        _filePath = filePath;
        _onLog = onLog;
        Directory.CreateDirectory(Path.GetDirectoryName(filePath)!);
        _writerTask = Task.Run(WriterLoopAsync);
    }

    public ILogger CreateLogger(string categoryName) => new SimpleFileLogger(categoryName, Enqueue, _onLog);

    public void Dispose()
    {
        try
        {
            _queue.CompleteAdding();
            _cts.Cancel();
            _writerTask.Wait(TimeSpan.FromSeconds(2));
        }
        catch { /* ignore */ }
    }

    private void Enqueue(string message)
    {
        if (!_queue.IsAddingCompleted)
        {
            try { _queue.Add(message); } catch { /* ignore */ }
        }
    }

    private async Task WriterLoopAsync()
    {
        try
        {
            using var stream = new FileStream(_filePath, FileMode.Append, FileAccess.Write, FileShare.Read);
            using var writer = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true };
            foreach (var msg in _queue.GetConsumingEnumerable(_cts.Token))
            {
                await writer.WriteLineAsync(msg).ConfigureAwait(false);
            }
        }
        catch (OperationCanceledException) { }
        catch (Exception ex)
        {
            Debug.WriteLine($"SimpleFileLogger write failed: {ex}");
        }
    }
}

internal sealed class SimpleFileLogger : ILogger
{
    private readonly string _category;
    private readonly Action<string> _sink;
    private readonly Action<LogLevel, string, string, Exception?>? _onLog;

    public SimpleFileLogger(string category, Action<string> sink, Action<LogLevel, string, string, Exception?>? onLog)
    {
        _category = category;
        _sink = sink;
        _onLog = onLog;
    }

    public IDisposable BeginScope<TState>(TState state) where TState : notnull => NullScope.Instance;
    public bool IsEnabled(LogLevel logLevel) => logLevel != LogLevel.None;

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state, Exception? exception, Func<TState, Exception?, string> formatter)
    {
        if (!IsEnabled(logLevel)) return;
        var now = DateTimeOffset.Now;
        var message = formatter(state, exception);
        var line = $"{now:yyyy-MM-dd HH:mm:ss.fff zzz} [{logLevel}] {_category}: {message}";
        if (exception != null)
            line += $"{Environment.NewLine}{exception}";
        _sink(line);
        try { _onLog?.Invoke(logLevel, _category, message, exception); } catch { }
    }

    private sealed class NullScope : IDisposable
    {
        public static readonly NullScope Instance = new();
        public void Dispose() { }
    }
}

internal static class SimpleFileLoggerExtensions
{
    public static ILoggingBuilder AddSimpleFile(this ILoggingBuilder builder, string filePath, Action<LogLevel, string, string, Exception?>? onLog = null)
    {
        builder.AddProvider(new SimpleFileLoggerProvider(filePath, onLog));
        return builder;
    }
}
