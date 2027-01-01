using PersonIdentificationSystem.Domain.Exceptions;
using PersonIdentificationSystem.Domain.Organizations;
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

    /// <summary>A position is both coordinates or neither, on the globe.</summary>
    public static (double? Latitude, double? Longitude) Position(double? latitude, double? longitude)
    {
        if (latitude is null && longitude is null)
        {
            return (null, null);
        }

        if (latitude is not { } lat || longitude is not { } lon)
        {
            throw new DomainException("A position needs both a latitude and a longitude.");
        }

        if (!double.IsFinite(lat) || lat is < -90 or > 90)
        {
            throw new DomainException("The latitude is between -90 and 90.");
        }

        if (!double.IsFinite(lon) || lon is < -180 or > 180)
        {
            throw new DomainException("The longitude is between -180 and 180.");
        }

        return (lat, lon);
    }

    /// <summary>
    /// A camera of an access control organization watches a zone. Elsewhere there are no zones.
    /// </summary>
    public static (Guid? ZoneId, CameraDirection? Direction) Placement(
        OrganizationMode mode, Guid? zoneId, CameraDirection? direction)
    {
        if (direction is { } value && !Enum.IsDefined(value))
        {
            throw new DomainException("Unknown direction.");
        }

        if (mode == OrganizationMode.AccessControl)
        {
            return zoneId is null ? throw new DomainException("A camera requires a zone.") : (zoneId, direction);
        }

        return zoneId is null && direction is null
            ? (null, null)
            : throw new DomainException("Only access control cameras have a zone or a direction.");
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
