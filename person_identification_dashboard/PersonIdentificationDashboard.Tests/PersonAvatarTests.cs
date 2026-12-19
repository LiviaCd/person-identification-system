using PersonIdentificationDashboard.Domain.Persons;
using Xunit;

namespace PersonIdentificationDashboard.Tests;

public sealed class PersonAvatarTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 10, 0, 0, 0, TimeSpan.Zero);

    [Fact]
    public void ANewPersonHasNoAvatar() =>
        Assert.Null(Person.Register("Ada", null, Now).Avatar);

    [Fact]
    public void TheNewestPictureReplacesTheOldOne()
    {
        var person = Person.Register("Ada", null, Now);
        person.SetAvatar([1]);

        person.SetAvatar([2]);

        Assert.Equal(new byte[] { 2 }, person.Avatar);
    }

    [Fact]
    public void AMissingPictureKeepsTheCurrentOne()
    {
        var person = Person.Register("Ada", null, Now);
        person.SetAvatar([1]);

        person.SetAvatar(null);
        person.SetAvatar([]);

        Assert.Equal(new byte[] { 1 }, person.Avatar);
    }
}
