namespace PersonIdentificationDashboard.Vision.Clients;

public sealed class DashboardUnavailableException(string message, Exception? inner = null) : Exception(message, inner);
