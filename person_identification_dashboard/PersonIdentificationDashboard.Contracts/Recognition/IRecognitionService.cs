using PersonIdentificationDashboard.Contracts.Imaging;

namespace PersonIdentificationDashboard.Contracts.Recognition;

/// <summary>Owns the face templates. Everything else asks it who a face is.</summary>
public interface IRecognitionService
{
    /// <summary>Identifies a face that Vision located in <paramref name="frame"/>.</summary>
    Task<FaceMatch> IdentifyAsync(RawImageFrame frame, DetectedFace face, CancellationToken cancellationToken);

    /// <summary>Identifies the main face of a photo. Null if the photo has no face.</summary>
    Task<FaceMatch?> IdentifyPhotoAsync(Stream photo, CancellationToken cancellationToken);

    /// <summary>Stores a template of the main face of a photo. Null if the photo has no face.</summary>
    Task<EnrolledFace?> EnrollAsync(Guid personId, Stream photo, CancellationToken cancellationToken);

    Task<IReadOnlyList<EnrolledFace>> GetFacesAsync(IReadOnlyCollection<Guid> personIds, CancellationToken cancellationToken);

    /// <summary>Deletes every template of a person. Safe to call when there are none.</summary>
    Task RemovePersonAsync(Guid personId, CancellationToken cancellationToken);
}
