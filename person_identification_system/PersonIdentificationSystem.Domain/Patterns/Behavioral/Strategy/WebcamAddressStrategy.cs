using System.Globalization;
using PersonIdentificationSystem.Domain.Cameras;
using PersonIdentificationSystem.Domain.Exceptions;

namespace PersonIdentificationSystem.Domain.Patterns.Behavioral.Strategy;

/// <summary>A webcam is the number of the device on the machine that runs Vision.</summary>
public sealed class WebcamAddressStrategy : ICameraAddressStrategy
{
    private const int MaxIndex = 63;

    public CameraKind Kind => CameraKind.Webcam;

    public string Normalize(string address) =>
        int.TryParse(address.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var index) && index <= MaxIndex
            ? index.ToString(CultureInfo.InvariantCulture)
            : throw new DomainException($"A webcam address is a device number from 0 to {MaxIndex}.");

    public string Label(string address) => $"camera {address}";
}
