using PersonIdentificationSystem.Domain.Exceptions;
using PersonIdentificationSystem.Domain.Patterns.Behavioral.Strategy;

namespace PersonIdentificationSystem.Domain.Cameras;

/// <summary>The rules every camera must meet, used when one is built and when one is edited.</summary>
internal static class CameraRules
{
    public const int MaxName = 100;
    public const int MaxLocation = 200;
    public const int MaxAddress = 500;

    public static string Name(string? name)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainException("A camera requires a name.");
        }

        var clean = name.Trim();
        return clean.Length <= MaxName ? clean : throw new DomainException($"A camera name has at most {MaxName} characters.");
    }

    public static string? Location(string? location)
    {
        if (string.IsNullOrWhiteSpace(location))
        {
            return null;
        }

        var clean = location.Trim();
        return clean.Length <= MaxLocation ? clean : throw new DomainException($"A location has at most {MaxLocation} characters.");
    }

    /// <summary>Checks the address with the strategy of the camera kind and returns it in its normal form.</summary>
    public static string Address(CameraKind kind, string? address)
    {
        if (string.IsNullOrWhiteSpace(address))
        {
            throw new DomainException("A camera requires an address.");
        }

        if (address.Length > MaxAddress)
        {
            throw new DomainException($"A camera address has at most {MaxAddress} characters.");
        }

        return CameraAddressStrategies.For(kind).Normalize(address);
    }
}
