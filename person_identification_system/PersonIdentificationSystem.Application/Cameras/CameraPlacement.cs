using PersonIdentificationSystem.Application.Common.Interfaces;
using PersonIdentificationSystem.Domain.Access;
using PersonIdentificationSystem.Domain.Exceptions;
using PersonIdentificationSystem.Domain.Organizations;

namespace PersonIdentificationSystem.Application.Cameras;

/// <summary>What a camera command needs to know to check where the camera is put.</summary>
public sealed class CameraPlacement(
    IOrganizationRepository organizations,
    IZoneRepository zones,
    ICurrentOrganization organization)
{
    /// <summary>Refuses a zone that is not one of the organization's, and returns its mode.</summary>
    public async Task<OrganizationMode> CheckAsync(Guid? zoneId, CancellationToken cancellationToken)
    {
        if (zoneId is { } id && await zones.GetByIdAsync(id, cancellationToken) is null)
        {
            throw new DomainException("That zone does not exist.");
        }

        var current = organization.Id is { } organizationId
            ? await organizations.GetByIdAsync(organizationId, cancellationToken)
            : null;

        return current?.Mode ?? OrganizationMode.PublicSafety;
    }
}
