namespace PersonIdentificationDashboard.Persistence.Outbox;

public sealed class OutboxEntry
{
    public long Id { get; set; }
    public string Destination { get; set; } = string.Empty;
    public string Type { get; set; } = string.Empty;
    public byte[] Body { get; set; } = [];
    public DateTimeOffset CreatedAtUtc { get; set; }
}
