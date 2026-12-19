using Microsoft.Extensions.Logging.Abstractions;
using PersonIdentificationDashboard.Application.Cases;
using PersonIdentificationDashboard.Contracts.Alerts;
using PersonIdentificationDashboard.Application.Patterns.Behavioral.Observer;
using PersonIdentificationDashboard.Domain.Cases;
using PersonIdentificationDashboard.Domain.Patterns.Creational.Builder;
using Xunit;

namespace PersonIdentificationDashboard.Tests;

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

    [Fact]
    public async Task RepeatedSightingsMakeOneAlert()
    {
        var alerts = new AlertStore();
        var observer = new CaseAlertObserver(new ActiveCaseProvider(new Cases(Wanted())), alerts);

        await observer.OnPersonIdentifiedAsync(Seen(Now), CancellationToken.None);
        await observer.OnPersonIdentifiedAsync(Seen(Now.AddSeconds(5)), CancellationToken.None);

        Assert.Equal(2, Assert.Single(alerts.Latest()).Sightings);
    }

    [Fact]
    public async Task ExpiredCaseRaisesNoAlert()
    {
        var alerts = new AlertStore();
        var observer = new CaseAlertObserver(new ActiveCaseProvider(new Cases(Wanted(Now.AddDays(1)))), alerts);

        await observer.OnPersonIdentifiedAsync(Seen(Now.AddDays(2)), CancellationToken.None);

        Assert.Empty(alerts.Latest());
    }
}
