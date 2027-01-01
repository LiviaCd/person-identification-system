using PersonIdentificationSystem.Application.Common.Interfaces;
using PersonIdentificationSystem.Domain.Organizations;

namespace PersonIdentificationSystem.Tests;

internal sealed class FakeOrganization(Guid? id) : ICurrentOrganization
{
    public FakeOrganization()
        : this(Organization.DefaultId)
    {
    }

    public Guid? Id { get; private set; } = id;

    public void Use(Guid organizationId) => Id = organizationId;
}
