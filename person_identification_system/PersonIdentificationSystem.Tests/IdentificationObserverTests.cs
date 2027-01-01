using PersonIdentificationSystem.Application.Patterns.Behavioral.Strategy.Sighting;
using Microsoft.Extensions.Logging.Abstractions;
using PersonIdentificationSystem.Application.Cases;
using PersonIdentificationSystem.Contracts.Alerts;
using PersonIdentificationSystem.Application.Patterns.Behavioral.Observer;
using PersonIdentificationSystem.Domain.Cases;
using PersonIdentificationSystem.Domain.Patterns.Creational.Builder;
using Xunit;

namespace PersonIdentificationSystem.Tests;

public sealed class IdentificationObserverTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 10, 0, 0, 0, TimeSpan.Zero);
    private static readonly Guid Person = Guid.NewGuid();

    private static PersonIdentified Seen(DateTimeOffset at) => new(Person, "Test", 0.7, at, "Live video");

    private static CaseFile Wanted(DateTimeOffset? validUntil = null) =>
        CaseFileBuilder.ForWantedPerson(Person, "Police").WithReferenceNumber("A-1").ValidUntil(validUntil).Build(Now);

    private sealed class Cases(params CaseFile[] items) : ICaseFileRepository
    {
        public Task<IReadOnlyList<CaseFile>> GetByPersonAsync(Guid personId, CancellationToken cancellationToken) =>
            Task.FromResult<IReadOnlyList<CaseFile>>(items);

        public void Add(CaseFile caseFile) => throw new NotSupportedException();
    }

    private sealed class Recorder(bool fails = false) : IIdentificationObserver
    {
        public int Calls { get; private set; }

        public Task OnPersonIdentifiedAsync(PersonIdentified identified, CancellationToken cancellationToken)
        {
            Calls++;
            return fails ? throw new InvalidOperationException() : Task.CompletedTask;
        }
    }

    [Fact]
    public async Task EveryAttachedObserverIsToldEvenIfOneFails()
    {
        var failing = new Recorder(fails: true);
        var second = new Recorder();
        var subject = new IdentificationSubject([failing, second], NullLogger<IdentificationSubject>.Instance);

        await subject.NotifyAsync(Seen(Now), CancellationToken.None);
        subject.Detach(second);
        await subject.NotifyAsync(Seen(Now), CancellationToken.None);

        Assert.Equal(2, failing.Calls);
        Assert.Equal(1, second.Calls);
    }

    private sealed class Outbox : IAlertOutbox
    {
        public List<AlertSighting> Sightings { get; } = [];

        public void Add(AlertSighting sighting) => Sightings.Add(sighting);

        public void Add(PersonDeleted deleted) => throw new NotSupportedException();
    }

    private static async Task<Outbox> Publish(params CaseFile[] cases)
    {
        var outbox = new Outbox();
        var strategy = new PublicSafetySightingStrategy(new ActiveCaseProvider(new Cases(cases)), outbox);
        await strategy.HandleAsync(
            new SightingContext(null, null, Guid.NewGuid(), Person, "Test", 0.7, Now.AddDays(2), "Live video"),
            CancellationToken.None);
        return outbox;
    }

    [Fact]
    public async Task APersonWithAnActiveCaseIsSentToAlerts() =>
        Assert.Single(Assert.Single((await Publish(Wanted())).Sightings).Cases);

    [Fact]
    public async Task APersonWithoutAnActiveCaseIsNotSentAnywhere()
    {
        Assert.Empty((await Publish()).Sightings);
        Assert.Empty((await Publish(Wanted(Now.AddDays(1)))).Sightings);
    }
}
