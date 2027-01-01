using PersonIdentificationSystem.Domain.Organizations;
using PersonIdentificationSystem.Domain.Common;
using PersonIdentificationSystem.Domain.Exceptions;
using PersonIdentificationSystem.Domain.Patterns.Behavioral.State;
using PersonIdentificationSystem.Domain.Patterns.Behavioral.Strategy;

namespace PersonIdentificationSystem.Domain.Cameras;

/// <summary>
/// A video source the system watches. Created only through
/// <see cref="Patterns.Creational.Builder.CameraBuilder"/>. Its connection status follows the
/// State pattern: see <see cref="ICameraState"/>.
/// </summary>
public sealed class Camera : Entity, IOrganizationOwned
{
    public Guid OrganizationId { get; private set; }

    public string Name { get; internal set; } = string.Empty;

    public CameraKind Kind { get; internal set; }

    /// <summary>Where the video comes from. May hold a password: show <see cref="Label"/> instead.</summary>
    public string Address { get; internal set; } = string.Empty;

    public string? Location { get; internal set; }

    public CameraStatus Status { get; private set; } = CameraStatus.Offline;

    public string? LastError { get; private set; }

    /// <summary>Where the camera stands, picked on the map. Both are set, or neither.</summary>
    public double? Latitude { get; internal set; }

    public double? Longitude { get; internal set; }

    /// <summary>Whether Vision watches this camera all the time, without anyone opening the Live page.</summary>
    public bool Monitored { get; internal set; }

    /// <summary>The zone it watches. Only in an access control organization.</summary>
    public Guid? ZoneId { get; internal set; }

    public CameraDirection? Direction { get; internal set; }

    public DateTimeOffset CreatedAtUtc { get; internal set; }

    public DateTimeOffset StatusChangedAtUtc { get; internal set; }

    /// <summary>A name for the source that is safe to show: no password and no token.</summary>
    public string Label => CameraAddressStrategies.For(Kind).Label(Address);

    /// <summary>Whether the address carries a user name or password. They are kept but never shown.</summary>
    public bool HasCredentials =>
        Kind is CameraKind.Rtsp or CameraKind.HttpStream
        && Uri.TryCreate(Address, UriKind.Absolute, out var uri)
        && !string.IsNullOrEmpty(uri.UserInfo);

    internal Camera()
    {
    }

    /// <summary>
    /// Changes the name, location and position (the position is replaced: none clears it). A new source needs <paramref name="kind"/> and
    /// <paramref name="address"/> together, and sets the camera offline until it is checked again.
    /// No <paramref name="zoneId"/> keeps the zone and the direction; with one, both are replaced.
    /// </summary>
    public void Edit(string name, string? location, CameraKind? kind, string? address, DateTimeOffset nowUtc, bool? monitored = null, double? latitude = null, double? longitude = null,
        OrganizationMode mode = OrganizationMode.PublicSafety, Guid? zoneId = null, CameraDirection? direction = null)
    {
        if ((kind is null) != (address is null))
        {
            throw new DomainException("A new source needs both a kind and an address.");
        }

        var newName = CameraRules.Name(name);
        var newLocation = CameraRules.Location(location);
        var (newLatitude, newLongitude) = CameraRules.Position(latitude, longitude);
        var (newZoneId, newDirection) = CameraRules.Placement(mode, zoneId ?? ZoneId, zoneId is null ? Direction : direction);
        var newAddress = kind is { } newKind ? CameraRules.Address(newKind, address) : null;

        Name = newName;
        Location = newLocation;
        Monitored = monitored ?? Monitored;
        Latitude = newLatitude;
        Longitude = newLongitude;
        ZoneId = newZoneId;
        Direction = newDirection;

        if (kind is { } sourceKind && (sourceKind != Kind || newAddress != Address))
        {
            Kind = sourceKind;
            Address = newAddress!;
            Move(CameraStates.Offline, null, nowUtc);
        }
    }

    public void BeginConnect(DateTimeOffset nowUtc) => Move(CameraStates.For(Status).BeginConnect(), null, nowUtc);

    public void MarkConnected(DateTimeOffset nowUtc) => Move(CameraStates.For(Status).MarkConnected(), null, nowUtc);

    public void MarkFailed(string reason, DateTimeOffset nowUtc) =>
        Move(CameraStates.For(Status).MarkFailed(), reason.Length <= 300 ? reason : reason[..300], nowUtc);

    public void Disconnect(DateTimeOffset nowUtc) => Move(CameraStates.For(Status).Disconnect(), null, nowUtc);

    private void Move(ICameraState state, string? error, DateTimeOffset nowUtc)
    {
        if (state.Status != Status)
        {
            StatusChangedAtUtc = nowUtc;
        }

        Status = state.Status;
        LastError = error;
    }
}
