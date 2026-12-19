namespace PersonIdentificationDashboard.Infrastructure.Messaging;

public sealed record OutboxMessage(string Type, byte[] Body);
