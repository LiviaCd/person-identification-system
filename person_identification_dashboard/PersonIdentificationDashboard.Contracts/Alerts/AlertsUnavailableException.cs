namespace PersonIdentificationDashboard.Contracts.Alerts;

/// <summary>The alerts cannot be read right now. Not the same as there being none.</summary>
public sealed class AlertsUnavailableException(string message, Exception? inner = null) : Exception(message, inner);
