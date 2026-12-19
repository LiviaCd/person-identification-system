using PersonIdentificationDashboard.Contracts.Recognition;

namespace PersonIdentificationDashboard.Vision.Clients;

public interface IFaceIdentifier
{
    Task<FaceMatch> IdentifyAsync(RawImageFrame frame, DetectedFace face, CancellationToken cancellationToken);
}
