using PersonIdentificationSystem.Application.Identification;
using PersonIdentificationSystem.Application.Identification.Queries.GetPersonTrace;
using PersonIdentificationSystem.Domain.Cameras;
using PersonIdentificationSystem.Domain.Exceptions;
using PersonIdentificationSystem.Domain.Patterns.Creational.Builder;
using PersonIdentificationSystem.Domain.Identification;
using PersonIdentificationSystem.Domain.Persons;
using Xunit;

namespace PersonIdentificationSystem.Tests;

public sealed class GetPersonTraceTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 30, 9, 0, 0, TimeSpan.Zero);

    private static IdentificationAttempt Seen(Guid person, string camera, int seconds, double confidence = 0.9, Guid? cameraId = null) =>
        IdentificationAttempt.Matched(person, confidence, T0.AddSeconds(seconds), camera: camera, cameraId: cameraId);

    private static GetPersonTraceQueryHandler Handler(Person? person, params IdentificationAttempt[] attempts) =>
        Handler(person, [], attempts);

    private static GetPersonTraceQueryHandler Handler(Person? person, Camera[] cameras, params IdentificationAttempt[] attempts) =>
        new(new FakePersons(person), new FakeAttempts(attempts), new FakeCameras(cameras), new UnrestrictedCameraTravelTimes());

    private static GetPersonTraceQuery Query(Guid id) => new(id, T0.AddHours(-1), T0.AddHours(1));

    [Fact]
    public async Task Returns_the_cameras_in_the_order_the_person_passed_them()
    {
        var person = Person.Register("Ana Pop", null, T0);
        var result = await Handler(
            person,
            Seen(person.Id, "gate", 0),
            Seen(person.Id, "hall", 60),
            Seen(person.Id, "lab", 120)).Handle(Query(person.Id), CancellationToken.None);

        var session = Assert.Single(result.Sessions);
        Assert.Equal(["gate", "hall", "lab"], session.Stops.Select(s => s.Camera));
    }

    [Fact]
    public async Task Weak_matches_and_repeats_are_reported_as_rejected()
    {
        var person = Person.Register("Ana Pop", null, T0);
        var result = await Handler(
            person,
            Seen(person.Id, "gate", 0),
            Seen(person.Id, "gate", 3),
            Seen(person.Id, "hall", 60, 0.2)).Handle(Query(person.Id), CancellationToken.None);

        Assert.Equal(2, result.Rejected.Count);
        Assert.Single(Assert.Single(result.Sessions).Stops);
    }

    [Fact]
    public async Task A_person_who_does_not_exist_is_reported()
    {
        await Assert.ThrowsAsync<PersonNotFoundException>(() =>
            Handler(null).Handle(Query(Guid.NewGuid()), CancellationToken.None));
    }

    [Fact]
    public async Task A_stop_gets_the_position_of_the_registered_camera_of_the_same_name()
    {
        var person = Person.Register("Ana Pop", null, T0);
        var gate = CameraBuilder.Named("Gate").Webcam(0).AtCoordinates(47.01, 28.86).Build(T0);
        var hall = CameraBuilder.Named("Hall").Webcam(1).Build(T0);

        var result = await Handler(
            person,
            [gate, hall],
            Seen(person.Id, "gate", 0),
            Seen(person.Id, "Hall", 60),
            Seen(person.Id, "rtsp://10.0.0.5/stream", 120)).Handle(Query(person.Id), CancellationToken.None);

        var stops = Assert.Single(result.Sessions).Stops;
        Assert.Equal((47.01, 28.86), (stops[0].Latitude, stops[0].Longitude));
        Assert.Null(stops[1].Latitude);
        Assert.Null(stops[2].Latitude);
    }

    [Fact]
    public async Task A_sighting_is_found_by_the_camera_id_even_after_the_camera_was_renamed()
    {
        var person = Person.Register("Ana Pop", null, T0);
        var gate = CameraBuilder.Named("Old name").Webcam(0).AtCoordinates(47.01, 28.86).Build(T0);
        gate.Edit("New name", null, null, null, T0, latitude: 47.01, longitude: 28.86);

        var result = await Handler(
            person,
            [gate],
            Seen(person.Id, "Old name", 0, cameraId: gate.Id),
            Seen(person.Id, "New name", 60, cameraId: gate.Id)).Handle(Query(person.Id), CancellationToken.None);

        // One camera, one name, and the position of that camera: the two sightings are not seen as a jump.
        var stops = Assert.Single(result.Sessions).Stops;
        Assert.All(stops, s => Assert.Equal(("New name", 47.01), (s.Camera, s.Latitude)));
    }

    [Fact]
    public async Task A_sighting_without_an_id_is_still_found_by_its_name()
    {
        var person = Person.Register("Ana Pop", null, T0);
        var gate = CameraBuilder.Named("Gate").Webcam(0).AtCoordinates(47.01, 28.86).Build(T0);

        var result = await Handler(person, [gate], Seen(person.Id, "gate", 0)).Handle(Query(person.Id), CancellationToken.None);

        Assert.Equal(47.01, Assert.Single(Assert.Single(result.Sessions).Stops).Latitude);
    }

    private sealed class FakeCameras(Camera[] cameras) : ICameraRepository
    {
        public Task<IReadOnlyList<Camera>> GetAllOfAllOrganizationsAsync(CancellationToken cancellationToken) => GetAllAsync(cancellationToken);
        public Task<Guid?> FindOrganizationAsync(Guid cameraId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<Camera?> GetByIdAsync(Guid id, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<IReadOnlyList<Camera>> GetAllAsync(CancellationToken cancellationToken) => Task.FromResult<IReadOnlyList<Camera>>(cameras);
        public Task<bool> NameExistsAsync(string name, Guid? exceptId, CancellationToken cancellationToken) => throw new NotSupportedException();
        public void Add(Camera camera) => throw new NotSupportedException();
        public void Remove(Camera camera) => throw new NotSupportedException();
    }

    private sealed class FakePersons(Person? person) : IPersonRepository
    {
        public Task<Person?> GetByIdAsync(Guid id, CancellationToken cancellationToken) => Task.FromResult(person);
        public Task<IReadOnlyList<Person>> GetPageAsync(int skip, int take, string? search, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<int> CountAsync(string? search, CancellationToken cancellationToken) => throw new NotSupportedException();
        public void Add(Person person) => throw new NotSupportedException();
        public void Remove(Person person) => throw new NotSupportedException();
    }

    private sealed class FakeAttempts(IReadOnlyList<IdentificationAttempt> attempts) : IIdentificationAttemptRepository
    {
        public void Add(IdentificationAttempt attempt) => throw new NotSupportedException();
        public Task<IReadOnlyList<IdentificationAttempt>> GetPageAsync(int skip, int take, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<bool> ExistsAsync(Guid id, CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<int> CountAsync(CancellationToken cancellationToken) => throw new NotSupportedException();
        public Task<IReadOnlyList<IdentificationAttempt>> GetSinceAsync(DateTimeOffset sinceUtc, CancellationToken cancellationToken) => throw new NotSupportedException();

        public Task<IReadOnlyList<IdentificationAttempt>> GetCameraMatchesAsync(
            Guid personId, DateTimeOffset fromUtc, DateTimeOffset toUtc, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<IdentificationAttempt>>(attempts.ToList());
    }
}
