using PersonIdentificationSystem.Contracts.Recognition;
using PersonIdentificationSystem.Contracts.Vision;

namespace PersonIdentificationSystem.Vision.Sessions;

/// <summary>Identifies one tracked face and records it for the history if due.</summary>
public sealed class TrackIdentifier(
    IFaceIdentifier identifier,
    IPersonDirectory persons,
    ISightingOutbox sightings,
    TimeProvider clock,
    ILogger<TrackIdentifier> logger)
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(1);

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

        // Record what the track now says, unless this result is still waiting for confirmation.
        if (request.Track.PersonId == personId && throttle.ShouldLog(personId, now))
        {
            sightings.Add(new SightingRecorded(Guid.NewGuid(), personId, match.Confidence, now, camera, cameraId, organizationId));
        }
    }
}
