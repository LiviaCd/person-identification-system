using PersonIdentificationDashboard.Contracts.Imaging;

namespace PersonIdentificationDashboard.Contracts.Vision;

/// <summary>Finds faces in a decoded image without identifying them.</summary>
public interface IFaceLocator
{
    Task<IReadOnlyList<DetectedFace>> DetectFacesAsync(RawImageFrame frame, CancellationToken cancellationToken);
}
