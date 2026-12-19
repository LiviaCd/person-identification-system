namespace PersonIdentificationDashboard.Contracts.Recognition;

public sealed class RecognitionUnavailableException(string message, Exception? inner = null) : Exception(message, inner);
