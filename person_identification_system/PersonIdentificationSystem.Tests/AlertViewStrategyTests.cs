using PersonIdentificationSystem.Contracts.Alerts;
using PersonIdentificationSystem.Application.Patterns.Behavioral.Observer;
using PersonIdentificationSystem.Application.Patterns.Behavioral.Strategy;
using PersonIdentificationSystem.Domain.Cases;
using PersonIdentificationSystem.Domain.Users;
using Xunit;

namespace PersonIdentificationSystem.Tests;

public sealed class AlertViewStrategyTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 10, 0, 0, 0, TimeSpan.Zero);

    private static readonly IAlertViewStrategy[] Strategies =
        [new FullAccessAlertView(), new MissingPersonsAlertView(), new AnonymousAlertView()];

    private static readonly CaseAlert[] Alerts = [Alert(CaseType.Missing), Alert(CaseType.Wanted)];

    private static CaseAlert Alert(CaseType type) =>
        new(Guid.NewGuid(), type, "REF", Guid.NewGuid(), "Test", 0.7, "Photo", Now, Now, 1);

    [Fact]
    public void EveryRoleOfAnOrganizationHasExactlyOneStrategy() =>
        Assert.All(
            Enum.GetValues<UserRole>().Where(r => r != UserRole.PlatformAdministrator),
            role => Assert.Single(Strategies, s => s.Handles(role)));

    [Fact]
    public void ThePlatformAdministratorSeesNoAlerts() =>
        Assert.DoesNotContain(Strategies, s => s.Handles(UserRole.PlatformAdministrator));

    [Fact]
    public void FullAccessSeesEverything()
    {
        var views = new FullAccessAlertView().Apply(Alerts);

        Assert.Equal(2, views.Count);
        Assert.All(views, v => Assert.NotNull(v.PersonId));
    }

    [Fact]
    public void MissingPersonsOrganizationSeesNoWantedPersons()
    {
        var view = Assert.Single(new MissingPersonsAlertView().Apply(Alerts));

        Assert.Equal(CaseType.Missing, view.Type);
        Assert.Null(view.PersonId);
    }

    [Fact]
    public void OperatorLearnsNothingAboutThePerson() =>
        Assert.All(new AnonymousAlertView().Apply(Alerts), v =>
        {
            Assert.Null(v.FullName);
            Assert.Null(v.PersonId);
            Assert.Null(v.Type);
            Assert.Null(v.ReferenceNumber);
            Assert.Null(v.Confidence);
        });
}
