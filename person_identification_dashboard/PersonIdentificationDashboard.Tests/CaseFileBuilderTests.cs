using PersonIdentificationDashboard.Domain.Exceptions;
using PersonIdentificationDashboard.Domain.Patterns.Creational.Builder;
using Xunit;

namespace PersonIdentificationDashboard.Tests;

public sealed class CaseFileBuilderTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 10, 0, 0, 0, TimeSpan.Zero);
    private static readonly Guid Person = Guid.NewGuid();

    [Fact]
    public void BuildsAMissingPersonCase()
    {
        var caseFile = CaseFileBuilder.ForMissingPerson(Person, " Police ")
            .LastSeen("Central station", Now.AddDays(-1))
            .WithDescription("  ")
            .Build(Now);

        Assert.Equal("Police", caseFile.Institution);
        Assert.Equal("Central station", caseFile.LastSeenLocation);
        Assert.Null(caseFile.Description);
    }

    [Fact]
    public void MissingPersonNeedsALastSighting() =>
        Assert.Throws<DomainException>(() => CaseFileBuilder.ForMissingPerson(Person, "Police").Build(Now));

    [Fact]
    public void WantedPersonNeedsAReferenceNumber() =>
        Assert.Throws<DomainException>(() => CaseFileBuilder.ForWantedPerson(Person, "Police").Build(Now));

    [Fact]
    public void ValidityCannotEndInThePast() =>
        Assert.Throws<DomainException>(() => CaseFileBuilder.ForWantedPerson(Person, "Police")
            .WithReferenceNumber("A-1")
            .ValidUntil(Now.AddDays(-1))
            .Build(Now));
}
