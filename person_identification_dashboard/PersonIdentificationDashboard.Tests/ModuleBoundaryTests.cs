using PersonIdentificationDashboard.Application.Patterns.Behavioral.Observer;
using PersonIdentificationDashboard.Application.Recognition;
using PersonIdentificationDashboard.Domain.Faces;
using PersonIdentificationDashboard.Infrastructure.Patterns.Creational.Singleton;
using Xunit;

namespace PersonIdentificationDashboard.Tests;

/// <summary>Fails when code reaches into another module's internals instead of using its contract.</summary>
public sealed class ModuleBoundaryTests
{
    private const string Root = "PersonIdentificationDashboard.";

    private static readonly Type[] Types =
    [
        .. typeof(RecognitionService).Assembly.GetTypes(),
        .. typeof(FaceModels).Assembly.GetTypes(),
    ];

    private static IEnumerable<Type> Dependencies(Type type) =>
        type.GetConstructors().SelectMany(c => c.GetParameters()).Select(p => p.ParameterType);

    [Theory]
    [InlineData(typeof(IFaceTemplateRepository), Root + "Application.Recognition")]
    [InlineData(typeof(IFaceEmbedder), Root + "Application.Recognition")]
    [InlineData(typeof(AlertStore), Root + "Application.Patterns.Behavioral.Observer")]
    public void ModuleInternalsAreUsedOnlyInsideTheModule(Type internalType, string module) =>
        Assert.Empty(Types.Where(t => t.Namespace != module && Dependencies(t).Contains(internalType)));

    [Fact]
    public void AlertsDoesNotReadDashboardData() =>
        Assert.Empty(Types
            .Where(t => t.Namespace == Root + "Application.Patterns.Behavioral.Observer")
            .SelectMany(Dependencies)
            .Where(d => d.Namespace?.StartsWith(Root + "Domain") == true));
}
