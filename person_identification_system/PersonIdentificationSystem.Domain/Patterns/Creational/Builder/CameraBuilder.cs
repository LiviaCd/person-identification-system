using PersonIdentificationSystem.Domain.Cameras;
using PersonIdentificationSystem.Domain.Exceptions;

namespace PersonIdentificationSystem.Domain.Patterns.Creational.Builder;

/// <summary>
/// Builder: a camera has a name, a source of one of several kinds, and an optional location.
/// The values are gathered step by step and checked together by <see cref="Build"/>.
/// </summary>
public sealed class CameraBuilder
{
    private readonly string? _name;
    private CameraKind? _kind;
    private string? _address;
    private string? _location;
    private bool _monitored;
    private double? _latitude;
    private double? _longitude;

    private CameraBuilder(string? name) => _name = name;

    public static CameraBuilder Named(string? name) => new(name);

    public CameraBuilder Webcam(int deviceNumber) => From(CameraKind.Webcam, deviceNumber.ToString(System.Globalization.CultureInfo.InvariantCulture));

    public CameraBuilder Rtsp(string url) => From(CameraKind.Rtsp, url);

    public CameraBuilder HttpStream(string url) => From(CameraKind.HttpStream, url);

    public CameraBuilder VideoFile(string path) => From(CameraKind.VideoFile, path);

    public CameraBuilder From(CameraKind kind, string? address)
    {
        _kind = kind;
        _address = address;
        return this;
    }

    public CameraBuilder At(string? location)
    {
        _location = location;
        return this;
    }

    public CameraBuilder AtCoordinates(double? latitude, double? longitude)
    {
        _latitude = latitude;
        _longitude = longitude;
        return this;
    }

    public CameraBuilder Monitored(bool monitored = true)
    {
        _monitored = monitored;
        return this;
    }

    public Camera Build(DateTimeOffset nowUtc)
    {
        var name = CameraRules.Name(_name);
        var kind = _kind ?? throw new DomainException("A camera requires a source.");

        var (latitude, longitude) = CameraRules.Position(_latitude, _longitude);

        return new Camera
        {
            Name = name,
            Kind = kind,
            Address = CameraRules.Address(kind, _address),
            Location = CameraRules.Location(_location),
            Monitored = _monitored,
            Latitude = latitude,
            Longitude = longitude,
            CreatedAtUtc = nowUtc,
            StatusChangedAtUtc = nowUtc,
        };
    }
}
