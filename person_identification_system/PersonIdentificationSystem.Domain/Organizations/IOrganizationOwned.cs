namespace PersonIdentificationSystem.Domain.Organizations;

/// <summary>Data that belongs to one organization. The id is set when it is first saved.</summary>
public interface IOrganizationOwned
{
    Guid OrganizationId { get; }
}
