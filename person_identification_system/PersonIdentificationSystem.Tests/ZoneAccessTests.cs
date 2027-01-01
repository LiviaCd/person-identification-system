using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using PersonIdentificationSystem.Application.Access.Commands.CreateZone;
using PersonIdentificationSystem.Application.Access.Commands.DeleteZone;
using PersonIdentificationSystem.Application.Access.Commands.GrantAccess;
using PersonIdentificationSystem.Application.Access.Commands.RevokeAccess;
using PersonIdentificationSystem.Application.Access.Queries.ListPersonAccess;
using PersonIdentificationSystem.Application.Cameras;
using PersonIdentificationSystem.Domain.Access;
using PersonIdentificationSystem.Domain.Cameras;
using PersonIdentificationSystem.Domain.Exceptions;
using PersonIdentificationSystem.Domain.Organizations;
using PersonIdentificationSystem.Domain.Patterns.Creational.Builder;
using PersonIdentificationSystem.Domain.Persons;
using PersonIdentificationSystem.Persistence;
using PersonIdentificationSystem.Persistence.Repositories;
using Xunit;

namespace PersonIdentificationSystem.Tests;

public sealed class ZoneAccessTests : IDisposable
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 12, 0, 0, TimeSpan.Zero);

    private readonly SqliteConnection _connection = new("Data Source=:memory:");
    private readonly Organization _company = Organization.Create("Company", OrganizationMode.AccessControl, Now);
    private readonly Organization _other = Organization.Create("Other", OrganizationMode.AccessControl, Now);

    public ZoneAccessTests()
    {
        _connection.Open();
        using var db = Open(_company);
        db.Database.EnsureCreated();
        db.Organizations.AddRange(_company, _other);
        db.SaveChanges();
    }

    public void Dispose() => _connection.Dispose();

    private AppDbContext Open(Organization organization) => new(
        new DbContextOptionsBuilder<AppDbContext>().UseSqlite(_connection).Options,
        new FakeOrganization(organization.Id));

    private static Task<Guid> CreateZone(AppDbContext db, string name, ZoneKind kind, Guid? parent = null) =>
        new CreateZoneCommandHandler(new ZoneRepository(db), new UnitOfWork(db))
            .Handle(new CreateZoneCommand(name, kind, parent), default);

    private static async Task<Guid> Register(AppDbContext db)
    {
        var person = Person.Register("Ada Lovelace", null, Now);
        db.Persons.Add(person);
        await db.SaveChangesAsync();
        return person.Id;
    }

    private static Task<Guid> Grant(AppDbContext db, Guid person, Guid zone) =>
        new GrantAccessCommandHandler(new PersonRepository(db), new ZoneRepository(db), new AccessGrantRepository(db), new UnitOfWork(db))
            .Handle(new GrantAccessCommand(person, zone, AccessDays.WorkingDays), default);

    [Fact]
    public async Task A_zone_must_be_part_of_the_right_kind_of_zone()
    {
        await using var db = Open(_company);
        var building = await CreateZone(db, "HQ", ZoneKind.Building);
        var floor = await CreateZone(db, "Floor 1", ZoneKind.Floor, building);

        await CreateZone(db, "Server room", ZoneKind.Compartment, floor);
        await Assert.ThrowsAsync<DomainException>(() => CreateZone(db, "Floor 2", ZoneKind.Floor));
        await Assert.ThrowsAsync<DomainException>(() => CreateZone(db, "Annex", ZoneKind.Building, building));
        await Assert.ThrowsAsync<DomainException>(() => CreateZone(db, "Room", ZoneKind.Compartment, building));
        await Assert.ThrowsAsync<DomainException>(() => CreateZone(db, "floor 1", ZoneKind.Floor, building));
    }

    [Fact]
    public async Task A_zone_with_zones_or_cameras_inside_is_kept()
    {
        await using var db = Open(_company);
        var building = await CreateZone(db, "HQ", ZoneKind.Building);
        var floor = await CreateZone(db, "Floor 1", ZoneKind.Floor, building);
        db.Cameras.Add(CameraBuilder.Named("Door").Webcam(0).For(OrganizationMode.AccessControl).InZone(floor).Build(Now));
        await db.SaveChangesAsync();
        var delete = new DeleteZoneCommandHandler(new ZoneRepository(db), new UnitOfWork(db));

        await Assert.ThrowsAsync<DomainException>(() => delete.Handle(new DeleteZoneCommand(building), default));
        await Assert.ThrowsAsync<DomainException>(() => delete.Handle(new DeleteZoneCommand(floor), default));
    }

    [Fact]
    public async Task Access_is_listed_with_the_path_of_the_zone_and_goes_with_the_person()
    {
        await using var db = Open(_company);
        var building = await CreateZone(db, "HQ", ZoneKind.Building);
        var floor = await CreateZone(db, "Floor 1", ZoneKind.Floor, building);
        var person = await Register(db);
        var grant = await Grant(db, person, floor);
        var list = new ListPersonAccessQueryHandler(new AccessGrantRepository(db), new ZoneRepository(db));

        Assert.Equal("HQ / Floor 1", Assert.Single(await list.Handle(new ListPersonAccessQuery(person), default)).Zone);

        var revoke = new RevokeAccessCommandHandler(new AccessGrantRepository(db), new UnitOfWork(db));
        await Assert.ThrowsAsync<DomainException>(() => revoke.Handle(new RevokeAccessCommand(Guid.NewGuid(), grant), default));

        db.Persons.Remove(await db.Persons.SingleAsync());
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();
        Assert.Empty(await db.AccessGrants.ToListAsync());
    }

    [Fact]
    public async Task Zones_and_access_stay_in_their_organization()
    {
        Guid zone, person;
        await using (var db = Open(_company))
        {
            zone = await CreateZone(db, "HQ", ZoneKind.Building);
            person = await Register(db);
            await Grant(db, person, zone);
        }

        await using var other = Open(_other);
        Assert.Empty(await new ZoneRepository(other).GetAllAsync(default));
        Assert.Empty(await new AccessGrantRepository(other).GetByPersonAsync(person, default));
        await Assert.ThrowsAsync<DomainException>(() => CreateZone(other, "Floor", ZoneKind.Floor, zone));
        var own = await Register(other);
        await Assert.ThrowsAsync<DomainException>(() => Grant(other, own, zone));

        var placement = new CameraPlacement(new OrganizationRepository(other), new ZoneRepository(other), new FakeOrganization(_other.Id));
        await Assert.ThrowsAsync<DomainException>(() => placement.CheckAsync(zone, default));
        Assert.Equal(OrganizationMode.AccessControl, await placement.CheckAsync(null, default));
    }

    [Fact]
    public void A_camera_has_a_zone_in_access_control_and_none_elsewhere()
    {
        var zone = Guid.NewGuid();
        CameraBuilder Camera() => CameraBuilder.Named("Door").Webcam(0);

        Assert.Throws<DomainException>(() => Camera().For(OrganizationMode.AccessControl).Build(Now));
        Assert.Throws<DomainException>(() => Camera().InZone(zone).Build(Now));

        var camera = Camera().For(OrganizationMode.AccessControl).InZone(zone, CameraDirection.Entry).Build(Now);
        camera.Edit("Back door", null, null, null, Now, mode: OrganizationMode.AccessControl);

        Assert.Equal((zone, CameraDirection.Entry), (camera.ZoneId, camera.Direction));
    }

    [Theory]
    [InlineData(AccessDays.None, null, null)]
    [InlineData(AccessDays.Monday, "08:00", null)]
    [InlineData(AccessDays.Monday, "08:00", "08:00")]
    public void A_grant_without_days_or_with_half_an_interval_is_refused(AccessDays days, string? from, string? to)
    {
        Assert.Throws<DomainException>(() => AccessGrant.Create(
            Guid.NewGuid(), Guid.NewGuid(), days,
            from is null ? null : TimeOnly.Parse(from), to is null ? null : TimeOnly.Parse(to), null, null));
    }
}
