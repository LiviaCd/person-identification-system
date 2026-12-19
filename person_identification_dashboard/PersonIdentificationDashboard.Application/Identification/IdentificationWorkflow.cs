using PersonIdentificationDashboard.Application.Common.Interfaces;
using PersonIdentificationDashboard.Contracts.Alerts;
using PersonIdentificationDashboard.Contracts.Recognition;
using PersonIdentificationDashboard.Domain.Common;
using PersonIdentificationDashboard.Domain.Identification;
using PersonIdentificationDashboard.Domain.Persons;

namespace PersonIdentificationDashboard.Application.Identification;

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

    /// <summary>
    /// Identifies one tracked face of a video session and records it in the history if due.
    /// </summary>
    public async Task IdentifyTrackAsync(
        FaceMatch match,
        FaceTracker tracker,
        FaceTracker.IdentificationRequest request,
        AttemptLogThrottle throttle,
        string? camera,
        CancellationToken cancellationToken)
    {
        var person = match.PersonId is { } id
            ? await personRepository.GetByIdAsync(id, cancellationToken)
            : null;
        if (person is null)
        {
            match = match with { PersonId = null };
        }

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

            // Inside the history limit, so observers are not called on every re-check.
            if (match.PersonId is { } seenId && person is not null)
            {
                await events.NotifyAsync(
                    new PersonIdentified(seenId, person.FullName, match.Confidence, now, "Live video", camera),
                    cancellationToken);
            }

            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }
}
