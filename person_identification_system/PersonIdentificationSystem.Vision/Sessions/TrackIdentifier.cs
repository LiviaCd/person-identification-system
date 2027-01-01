using PersonIdentificationSystem.Vision.Cameras;
using PersonIdentificationSystem.Contracts.Recognition;
using PersonIdentificationSystem.Contracts.Vision;

namespace PersonIdentificationSystem.Vision.Sessions;

/// <summary>Identifies one tracked face and records it for the history if due.</summary>
public sealed class TrackIdentifier(
    IFaceIdentifier identifier,
    IPersonDirectory persons,
    ISightingOutbox sightings,
    ICameraRegistry cameras,
    TimeProvider clock,
    ILogger<TrackIdentifier> logger)
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(1);

    // Long enough that walking past or a brief gesture does not count.
    private static readonly TimeSpan HiddenDelay = TimeSpan.FromSeconds(3);

    /// <summary>
    /// Records the faces that stay in view without being good enough to identify. Only a camera that keeps
    /// unknown faces cares: it guards a zone.
    /// </summary>
    public void ReportHidden(
        RawImageFrame frame,
        FaceTracker tracker,
        AttemptLogThrottle throttle,
        string camera,
        Guid? cameraId,
        Guid organizationId)
    {
        if (!KeepsUnknownFaces(cameraId))
        {
            return;
        }

        var now = clock.GetUtcNow();
        foreach (var face in tracker.TakeHidden(now, HiddenDelay))
        {
            if (throttle.ShouldLog(null, now))
            {
                sightings.Add(new SightingRecorded(
                    Guid.NewGuid(), null, 0, now, camera, cameraId, organizationId, FaceThumbnail.From(frame, face), FaceHidden: true));
            }
        }
    }

    private bool KeepsUnknownFaces(Guid? cameraId) =>
        cameraId is { } registered && cameras.Find(registered)?.KeepUnknownFaces == true;

    public async Task IdentifyAsync(
        RawImageFrame frame,
        FaceTracker tracker,
        FaceTracker.IdentificationRequest request,
        AttemptLogThrottle throttle,
        string camera,
        Guid? cameraId,
        Guid organizationId,
        CancellationToken cancellationToken)
    {
        FaceMatch match;
        string? name = null;
        try
        {
            match = await identifier.IdentifyAsync(frame, request.Face, organizationId, cancellationToken);
            if (match.PersonId is { } id)
            {
                name = await persons.GetNameAsync(id, organizationId, cancellationToken);
            }
        }
        catch (Exception ex) when (ex is RecognitionUnavailableException or DashboardUnavailableException)
        {
            // The video and the tracking go on; the face stays unidentified and is asked about again.
            logger.LogWarning("Face not identified: {Error}", ex.Message);
            await Task.Delay(RetryDelay, cancellationToken);
            return;
        }

        // Deleted in the Dashboard, and Recognition has not been told yet.
        var personId = name is null ? null : match.PersonId;

        var now = clock.GetUtcNow();
        if (!tracker.Assign(request, personId, name, match.Confidence, now))
        {
            return;
        }

        // Record what the track now says, unless this result is still waiting for confirmation. Nobody being
        // recognized is confirmed by a second result.
        var confirmed = personId is not null || tracker.IsConfirmedUnknown(request.Track);
        if (confirmed && request.Track.PersonId == personId && throttle.ShouldLog(personId, now))
        {
            var image = personId is null && KeepsUnknownFaces(cameraId) ? FaceThumbnail.From(frame, request.Face) : null;
            sightings.Add(new SightingRecorded(Guid.NewGuid(), personId, match.Confidence, now, camera, cameraId, organizationId, image));
        }
    }
}
