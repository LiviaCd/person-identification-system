using PersonIdentificationSystem.Application.Common.Interfaces;
using PersonIdentificationSystem.Contracts.Alerts;
using PersonIdentificationSystem.Contracts.Recognition;
using PersonIdentificationSystem.Contracts.Vision;
using PersonIdentificationSystem.Domain.Common;
using PersonIdentificationSystem.Domain.Identification;
using PersonIdentificationSystem.Domain.Persons;

namespace PersonIdentificationSystem.Application.Identification;

/// <summary>
/// Shared "given what Recognition answered, name the person and log the attempt" logic,
/// used by every identification entry point (single photo, live video frame, ...) so the
/// audit trail stays in exactly one place regardless of where the face came from.
/// </summary>
public sealed class IdentificationWorkflow(
    IPersonRepository personRepository,
    IIdentificationAttemptRepository identificationAttemptRepository,
    IUnitOfWork unitOfWork,
    IDateTimeProvider dateTimeProvider,
    IIdentificationEventPublisher events)
{
    public async Task<IdentificationResultDto> MatchAndLogAsync(FaceMatch match, CancellationToken cancellationToken)
    {
        var now = dateTimeProvider.UtcNow;
        string? matchedPersonName = null;

        if (match.PersonId is { } photoId && await personRepository.GetByIdAsync(photoId, cancellationToken) is null)
        {
            // Deleted here, and Recognition has not been told yet.
            match = match with { PersonId = null };
        }

        if (match.PersonId is { } matchedId)
        {
            var matchedPerson = await personRepository.GetByIdAsync(matchedId, cancellationToken);
            matchedPersonName = matchedPerson?.FullName;

            identificationAttemptRepository.Add(
                IdentificationAttempt.Matched(matchedId, match.Confidence, now));
        }
        else
        {
            identificationAttemptRepository.Add(IdentificationAttempt.NoMatch(match.Confidence, now));
        }

        if (match.PersonId is { } notifiedId && matchedPersonName is not null)
        {
            await events.NotifyAsync(
                new PersonIdentified(notifiedId, matchedPersonName, match.Confidence, now, "Photo"),
                cancellationToken);
        }

        // Saved after notifying: a message an observer staged is committed with the attempt.
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return new IdentificationResultDto(match.PersonId is not null, match.PersonId, matchedPersonName, match.Confidence);
    }

    /// <summary>Adds a camera sighting to the history. Safe to repeat with the same message.</summary>
    public async Task RecordSightingAsync(SightingRecorded sighting, CancellationToken cancellationToken)
    {
        if (await identificationAttemptRepository.ExistsAsync(sighting.Id, cancellationToken))
        {
            return;
        }

        if (sighting.PersonId is not { } personId)
        {
            identificationAttemptRepository.Add(IdentificationAttempt.NoMatch(sighting.Confidence, sighting.At, sighting.Id));
        }
        else if (await personRepository.GetByIdAsync(personId, cancellationToken) is { } person)
        {
            identificationAttemptRepository.Add(
                IdentificationAttempt.Matched(personId, sighting.Confidence, sighting.At, sighting.Id, sighting.Camera, sighting.CameraId));
            await events.NotifyAsync(
                new PersonIdentified(personId, person.FullName, sighting.Confidence, sighting.At, "Live video", sighting.Camera),
                cancellationToken);
        }
        else
        {
            return; // deleted since the camera saw them
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
