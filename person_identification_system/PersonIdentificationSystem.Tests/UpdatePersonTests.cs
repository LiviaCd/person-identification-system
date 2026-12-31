using PersonIdentificationSystem.Domain.Persons;
using Xunit;

namespace PersonIdentificationSystem.Tests;

public sealed class UpdatePersonTests
{
    [Theory]
    [InlineData("  EMP-7 ", "EMP-7")]
    [InlineData("   ", null)]
    [InlineData(null, null)]
    public void External_reference_is_trimmed_and_an_empty_one_is_removed(string? given, string? kept)
    {
        var person = Person.Register("Ada Lovelace", "OLD", DateTimeOffset.UnixEpoch);

        person.ChangeExternalReference(given);

        Assert.Equal(kept, person.ExternalReference);
    }
}
