using PersonIdentificationSystem.Domain.Organizations;
using PersonIdentificationSystem.Domain.Cameras;
using PersonIdentificationSystem.Application.Patterns.Behavioral.Strategy.Sighting;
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
    IIdentificationEventPublisher events,
    ICameraRepository cameras,
    IOrganizationRepository organizations,
    ICurrentOrganization organization,
    SightingStrategies strategies)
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

            // A photo has no camera and no door: in every mode, only a person with a case matters.
            await strategies.For(OrganizationMode.PublicSafety).HandleAsync(
                new SightingContext(null, null, Guid.NewGuid(), notifiedId, matchedPersonName, match.Confidence, now, "Photo"),
                cancellationToken);
        }

        // Saved after the strategy: a message it staged is committed with the attempt.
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

        string? personName = null;
        if (sighting.PersonId is { } personId)
        {
            if (await personRepository.GetByIdAsync(personId, cancellationToken) is not { } person)
            {
                return; // deleted since the camera saw them
            }

            personName = person.FullName;
            identificationAttemptRepository.Add(
                IdentificationAttempt.Matched(personId, sighting.Confidence, sighting.At, sighting.Id, sighting.Camera, sighting.CameraId));
            await events.NotifyAsync(
                new PersonIdentified(personId, personName, sighting.Confidence, sighting.At, "Live video", sighting.Camera),
                cancellationToken);
        }
        else
        {
            identificationAttemptRepository.Add(
                IdentificationAttempt.NoMatch(sighting.FaceHidden ? null : sighting.Confidence, sighting.At, sighting.Id, sighting.Camera, sighting.CameraId));
        }

        var current = organization.Id is { } organizationId
            ? await organizations.GetByIdAsync(organizationId, cancellationToken)
            : null;
        var camera = sighting.CameraId is { } cameraId ? await cameras.GetByIdAsync(cameraId, cancellationToken) : null;
        await strategies.For(current?.Mode ?? OrganizationMode.PublicSafety).HandleAsync(
            new SightingContext(
                current, camera, sighting.Id, sighting.PersonId, personName, sighting.Confidence, sighting.At,
                "Live video", sighting.Camera, sighting.FaceImage, sighting.FaceHidden),
            cancellationToken);

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }
}
