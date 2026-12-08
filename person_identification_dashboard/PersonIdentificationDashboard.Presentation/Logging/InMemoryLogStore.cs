using System.Collections.Concurrent;

namespace PersonIdentificationDashboard.Presentation.Logging;

public sealed record LogEntry(DateTimeOffset At, LogLevel Level, string Source, string Message, string? Exception);

/// <summary>
/// Keeps the latest log entries in memory for the Logs page: everything from this application
/// at Information or above, and warnings and errors from anywhere. Cleared on restart.
/// </summary>
public sealed class InMemoryLogStore : ILoggerProvider
{
    private const int Capacity = 1000;
    private const string ApplicationPrefix = "PersonIdentificationDashboard.";

    // Logs two lines for every request, which would push everything else out.
    private const string RequestLogPrefix = ApplicationPrefix + "Application.Common.Behaviors.LoggingBehavior";

    private readonly ConcurrentQueue<LogEntry> _entries = new();

    /// <summary>The stored entries, newest first.</summary>
    public IReadOnlyList<LogEntry> Latest() => _entries.Reverse().ToList();

    public ILogger CreateLogger(string categoryName) => new StoreLogger(this, categoryName);

    public void Dispose()
    {
    }

    private void Add(LogEntry entry)
    {
        _entries.Enqueue(entry);
        while (_entries.Count > Capacity)
        {
            _entries.TryDequeue(out _);
        }
    }

    private sealed class StoreLogger(InMemoryLogStore store, string category) : ILogger
    {
        private readonly LogLevel _minimum =
            category.StartsWith(ApplicationPrefix, StringComparison.Ordinal)
            && !category.StartsWith(RequestLogPrefix, StringComparison.Ordinal)
                ? LogLevel.Information
                : LogLevel.Warning;

        private readonly string _source = category[(category.LastIndexOf('.') + 1)..];

        public IDisposable? BeginScope<TState>(TState state) where TState : notnull => null;

        public bool IsEnabled(LogLevel logLevel) => logLevel >= _minimum && logLevel != LogLevel.None;

        public void Log<TState>(
            LogLevel logLevel,
            EventId eventId,
            TState state,
            Exception? exception,
            Func<TState, Exception?, string> formatter)
        {
            if (IsEnabled(logLevel))
            {
                store.Add(new LogEntry(
                    DateTimeOffset.Now, logLevel, _source, formatter(state, exception), exception?.ToString()));
            }
        }
    }
}
