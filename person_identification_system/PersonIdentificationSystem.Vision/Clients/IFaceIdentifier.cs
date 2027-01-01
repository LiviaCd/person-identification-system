using PersonIdentificationSystem.Contracts.Recognition;

namespace PersonIdentificationSystem.Vision.Clients;

public interface IFaceIdentifier
{
    Task<FaceMatch> IdentifyAsync(RawImageFrame frame, DetectedFace face, Guid organizationId, CancellationToken cancellationToken);
}
