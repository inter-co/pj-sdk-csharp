namespace Inter.Sdk;

using Microsoft.Extensions.Logging;

/// <summary>
/// Default SDK logger: keeps the historical behavior of writing to
/// logs/inter-sdk-{DayOfWeek}.log with weekly rotation (deletes the next
/// day's file on open). Used when the consumer does not inject an ILogger.
/// </summary>
internal sealed class InterFileLogger : ILogger
{
    private readonly StreamWriter _writer;
    private readonly object _lock = new object();

    /// <summary>
    /// Enables Debug/Trace levels in the file. Driven by InterSdk.SetDebug to
    /// preserve the historical behavior (bodies only when debug is on).
    /// </summary>
    internal bool DebugEnabled { get; set; }

    internal InterFileLogger()
    {
        if (!File.Exists("logs"))
        {
            Directory.CreateDirectory("logs");
        }
        string tomorrow = DateTime.Now.AddDays(1).DayOfWeek.ToString();
        string tomorrowPath = "logs/inter-sdk-" + tomorrow + ".log";
        if (File.Exists(tomorrowPath))
        {
            File.Delete(tomorrowPath);
        }
        string path = "logs/inter-sdk-" + DateTime.Now.DayOfWeek.ToString() + ".log";
        var fileStream = new FileStream(path, File.Exists(path) ? FileMode.Append : FileMode.Create);
        _writer = new StreamWriter(fileStream);
    }

    public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

    public bool IsEnabled(LogLevel logLevel) =>
        logLevel != LogLevel.None &&
        (logLevel > LogLevel.Debug || DebugEnabled);

    public void Log<TState>(LogLevel logLevel, EventId eventId, TState state,
        Exception? exception, Func<TState, Exception?, string> formatter)
    {
        if (!IsEnabled(logLevel))
        {
            return;
        }
        // The logger is shared statically across threads.
        lock (_lock)
        {
            _writer.Write(DateTime.Now.ToString());
            _writer.WriteLine(" " + formatter(state, exception));
            _writer.Flush();
        }
    }
}
