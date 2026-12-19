using PersonIdentificationSystem.Alerts;
using PersonIdentificationSystem.Application.Identification;
using PersonIdentificationSystem.Infrastructure.Recognition;
using PersonIdentificationSystem.Recognition;
using PersonIdentificationSystem.Vision.Sessions;
using Xunit;

namespace PersonIdentificationSystem.Tests;

/// <summary>Fails when one deployable starts depending on the insides of another.</summary>
public sealed class ModuleBoundaryTests
{
    private const string Root = "PersonIdentificationSystem.";

    private static IEnumerable<string> ReferencesOf(Type type) =>
        type.Assembly.GetReferencedAssemblies().Select(a => a.Name!).Where(name => name.StartsWith(Root)).Order();

    [Fact]
    public void TheAlertsServiceSharesOnlyContractsAndDomainTypes() =>
        Assert.Equal([Root + "Contracts", Root + "Domain"], ReferencesOf(typeof(AlertRepository)));

    [Fact]
    public void TheRecognitionServiceDependsOnNothingOfTheDashboard() =>
        Assert.Equal(
            [Root + "Contracts", Root + "Domain", Root + "Inference"],
            ReferencesOf(typeof(RecognitionService)));

    [Fact]
    public void TheVisionServiceDependsOnNothingOfTheDashboard() =>
        Assert.Equal(
            [Root + "Contracts", Root + "Inference"],
            ReferencesOf(typeof(TrackIdentifier)));

    [Theory]
    [InlineData(typeof(IdentificationWorkflow))]
    [InlineData(typeof(HttpRecognitionService))]
    public void TheDashboardReachesOtherServicesOnlyThroughContracts(Type dashboardType)
    {
        Assert.DoesNotContain(Root + "Recognition", ReferencesOf(dashboardType));
        Assert.DoesNotContain(Root + "Alerts", ReferencesOf(dashboardType));
        Assert.DoesNotContain(Root + "Vision", ReferencesOf(dashboardType));
    }
}
