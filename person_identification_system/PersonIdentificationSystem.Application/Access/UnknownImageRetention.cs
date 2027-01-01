using PersonIdentificationSystem.Application.Common.Interfaces;
using PersonIdentificationSystem.Domain.Access;
using PersonIdentificationSystem.Domain.Organizations;

namespace PersonIdentificationSystem.Application.Access;

/// <summary>Removes the pictures of unknown people once their organization's period has passed.</summary>
public sealed class UnknownImageRetention(
    IOrganizationRepository organizations,
    IAccessEventRepository events,
    IDateTimeProvider clock)
{
    public async Task<int> RemoveExpiredAsync(CancellationToken cancellationToken)
    {
        var removed = 0;
        foreach (var organization in await organizations.GetAllAsync(cancellationToken))
        {
            var before = clock.UtcNow.AddDays(-organization.UnknownImageDays);
            removed += await events.DeleteImagesBeforeAsync(organization.Id, before, cancellationToken);
        }

        return removed;
    }
}
