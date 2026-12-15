using PersonIdentificationDashboard.Domain.Faces;
using PersonIdentificationDashboard.Domain.Persons;
using Xunit;

namespace PersonIdentificationDashboard.Tests;

public sealed class PersonAvatarTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 10, 0, 0, 0, TimeSpan.Zero);

    private static FaceEmbedding Embedding() =>
        FaceEmbedding.Create(Enumerable.Repeat(0.1f, FaceEmbedding.ExpectedDimensions).ToArray());

    [Fact]
    public void ANewPersonHasNoAvatar() =>
        Assert.Null(Person.Register("Ada", null, Now).Avatar);

    [Fact]
    public void EnrollingWithAPictureKeepsIt()
    {
        var person = Person.Register("Ada", null, Now);

        person.EnrollFace(Embedding(), Now, [1, 2, 3]);

        Assert.Equal(new byte[] { 1, 2, 3 }, person.Avatar);
    }

    [Fact]
    public void TheNewestPictureReplacesTheOldOne()
    {
        var person = Person.Register("Ada", null, Now);
        person.EnrollFace(Embedding(), Now, [1]);

        person.EnrollFace(Embedding(), Now, [2]);

        Assert.Equal(new byte[] { 2 }, person.Avatar);
    }

    [Fact]
    public void EnrollingWithoutAPictureKeepsTheCurrentOne()
    {
        var person = Person.Register("Ada", null, Now);
        person.EnrollFace(Embedding(), Now, [1]);

        person.EnrollFace(Embedding(), Now);
        person.EnrollFace(Embedding(), Now, []);

        Assert.Equal(new byte[] { 1 }, person.Avatar);
        Assert.Equal(3, person.FaceTemplates.Count);
    }
}
