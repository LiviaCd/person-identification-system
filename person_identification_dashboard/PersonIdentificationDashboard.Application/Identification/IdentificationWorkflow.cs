using PersonIdentificationDashboard.Application.Common.Exceptions;
using PersonIdentificationDashboard.Application.Common.Interfaces;
using PersonIdentificationDashboard.Application.Patterns.Behavioral.Observer;
using PersonIdentificationDashboard.Domain.Common;
using PersonIdentificationDashboard.Domain.Faces;
using PersonIdentificationDashboard.Domain.Identification;
using PersonIdentificationDashboard.Domain.Persons;

namespace PersonIdentificationDashboard.Application.Identification;

/// <summary>
/// Shared "given an extracted face embedding, find the best match and log the attempt" logic,
/// used by every identification entry point (single photo, live video frame, ...) so the
/// matching policy and audit trail stay in exactly one place regardless of where the face
/// embedding came from.
/// </summary>
public sealed class IdentificationWorkflow(
    IPersonRepository personRepository,
    IIdentificationAttemptRepository identificationAttemptRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider,
    IdentificationSubject subject)
{
    public async Task<IdentificationResultDto> MatchAndLogAsync(FaceExtractionResult extraction, CancellationToken cancellationToken)
    {
        if (!extraction.FaceDetected)
        {
            throw new FaceNotDetectedException();
        }

        var probe = FaceEmbedding.Create(extraction.Embedding!);
        var allTemplates = await personRepository.GetAllFaceTemplatesAsync(cancellationToken);
        var match = FaceMatcher.FindBestMatch(probe, allTemplates);

        var now = dateTimeProvider.UtcNow;
        string? matchedPersonName = null;

        if (match.IsMatch)
        {
            var matchedPerson = await personRepository.GetByIdAsync(match.PersonId!.Value, cancellationToken);
            matchedPersonName = matchedPerson?.FullName;

            identificationAttemptRepository.Add(
                IdentificationAttempt.Matched(match.PersonId.Value, match.Confidence, now));
        }
        else
        {
            identificationAttemptRepository.Add(IdentificationAttempt.NoMatch(match.Confidence, now));
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);

        if (match.IsMatch && matchedPersonName is not null)
        {
            await subject.NotifyAsync(
                new PersonIdentified(match.PersonId!.Value, matchedPersonName, match.Confidence, now, "Photo"),
                cancellationToken);
        }

        return new IdentificationResultDto(match.IsMatch, match.PersonId, matchedPersonName, match.Confidence);
    }

    /// <summary>
    /// Identifies one tracked face of a video session and records it in the history if due.
    /// </summary>
    public async Task IdentifyTrackAsync(
        float[] embedding,
        FaceTracker tracker,
        FaceTracker.IdentificationRequest request,
        AttemptLogThrottle throttle,
        CancellationToken cancellationToken)
    {
        var allTemplates = await personRepository.GetAllFaceTemplatesAsync(cancellationToken);
        var match = FaceMatcher.FindBestMatch(FaceEmbedding.Create(embedding), allTemplates);

        var person = match.PersonId is { } id
            ? await personRepository.GetByIdAsync(id, cancellationToken)
            : null;

        var now = dateTimeProvider.UtcNow;
        if (!tracker.Assign(request, match.PersonId, person?.FullName, match.Confidence, now))
        {
            return;
        }

        // Record what the track now says, unless this result is still waiting for confirmation.
        var track = request.Track;
        if (track.PersonId != match.PersonId)
        {
            return;
        }

        if (throttle.ShouldLog(match.PersonId, now))
        {
            identificationAttemptRepository.Add(match.PersonId is { } matchedId
                ? IdentificationAttempt.Matched(matchedId, match.Confidence, now)
                : IdentificationAttempt.NoMatch(match.Confidence, now));
            await unitOfWork.SaveChangesAsync(cancellationToken);

            // Inside the history limit, so observers are not called on every re-check.
            if (match.PersonId is { } seenId && person is not null)
            {
                await subject.NotifyAsync(
                    new PersonIdentified(seenId, person.FullName, match.Confidence, now, "Live video"),
                    cancellationToken);
            }
        }
    }
}
