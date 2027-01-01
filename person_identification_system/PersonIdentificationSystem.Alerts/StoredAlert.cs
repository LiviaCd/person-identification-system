using PersonIdentificationSystem.Domain.Cases;

namespace PersonIdentificationSystem.Alerts;

public sealed class StoredAlert
{
    public int Id { get; set; }
    public Guid OrganizationId { get; set; }
    public Guid CaseId { get; set; }
    public CaseType Type { get; set; }
    public string? ReferenceNumber { get; set; }
    public Guid PersonId { get; set; }
    public string FullName { get; set; } = string.Empty;
    public double Confidence { get; set; }
    public string Source { get; set; } = string.Empty;
    public string? Camera { get; set; }
    public DateTimeOffset FirstSeenAt { get; set; }
    public DateTimeOffset LastSeenAt { get; set; }
    public int Sightings { get; set; }
}
