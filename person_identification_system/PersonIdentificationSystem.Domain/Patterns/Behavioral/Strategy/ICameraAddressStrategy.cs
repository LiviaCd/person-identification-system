using PersonIdentificationSystem.Domain.Cameras;

namespace PersonIdentificationSystem.Domain.Patterns.Behavioral.Strategy;

/// <summary>Strategy: how the address of one kind of camera is checked, cleaned and shown.</summary>
public interface ICameraAddressStrategy
{
    CameraKind Kind { get; }

    /// <summary>Returns the address in its normal form, or throws a domain error when it is not valid.</summary>
    string Normalize(string address);

    /// <summary>A name for the address that is safe to show: no password, no query.</summary>
    string Label(string address);
}
