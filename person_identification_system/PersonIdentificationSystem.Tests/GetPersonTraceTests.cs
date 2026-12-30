using PersonIdentificationSystem.Application.Identification;
using PersonIdentificationSystem.Application.Identification.Queries.GetPersonTrace;
using PersonIdentificationSystem.Domain.Exceptions;
using PersonIdentificationSystem.Domain.Identification;
using PersonIdentificationSystem.Domain.Persons;
using Xunit;

namespace PersonIdentificationSystem.Tests;

public sealed class GetPersonTraceTests
{
    private static readonly DateTimeOffset T0 = new(2026, 12, 30, 9, 0, 0, TimeSpan.Zero);

    private static IdentificationAttempt Seen(Guid person, string camera, int seconds, double confidence = 0.9) =>
        IdentificationAttempt.Matched(person, confidence, T0.AddSeconds(seconds), camera: camera);

    private static GetPersonTraceQueryHandler Handler(Person? person, params IdentificationAttempt[] attempts) =>
        new(new FakePersons(person), new FakeAttempts(attempts), new UnrestrictedCameraTravelTimes());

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
