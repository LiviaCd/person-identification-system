namespace PersonIdentificationDashboard.Contracts.Messaging;

public sealed record OutboxMessage(long Id, string Type, byte[] Body);
