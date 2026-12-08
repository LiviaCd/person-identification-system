namespace PersonIdentificationDashboard.Presentation.Logging;

public sealed record LogEntry(DateTimeOffset At, LogLevel Level, string Source, string Message, string? Exception);
