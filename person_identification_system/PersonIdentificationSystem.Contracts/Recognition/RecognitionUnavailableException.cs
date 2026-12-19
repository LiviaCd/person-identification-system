namespace PersonIdentificationSystem.Contracts.Recognition;

public sealed class RecognitionUnavailableException(string message, Exception? inner = null) : Exception(message, inner);
