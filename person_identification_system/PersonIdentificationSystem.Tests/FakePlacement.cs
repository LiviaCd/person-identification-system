using PersonIdentificationSystem.Application.Cameras;
using PersonIdentificationSystem.Domain.Access;
using PersonIdentificationSystem.Domain.Organizations;

namespace PersonIdentificationSystem.Tests;

/// <summary>A camera placement for an organization with no zones and no record, which counts as public safety.</summary>
internal static class FakePlacement
{
    public static CameraPlacement PublicSafety() => new(new NoOrganizations(), new NoZones(), new FakeOrganization());

    private sealed class NoOrganizations : IOrganizationRepository
    {
        public Task<Organization?> GetByIdAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult<Organization?>(null);

        public Task<IReadOnlyList<Organization>> GetAllAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<bool> NameExistsAsync(string name, CancellationToken cancellationToken) => throw new NotSupportedException();

        public void Add(Organization organization) => throw new NotSupportedException();
    }

    private sealed class NoZones : IZoneRepository
    {
        public Task<Zone?> GetByIdAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult<Zone?>(null);

        public Task<IReadOnlyList<Zone>> GetAllAsync(CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<bool> NameExistsAsync(string name, Guid? parentZoneId, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<bool> IsUsedAsync(Guid id, CancellationToken cancellationToken) => throw new NotSupportedException();

        public void Add(Zone zone) => throw new NotSupportedException();

        public void Remove(Zone zone) => throw new NotSupportedException();
    }
}
