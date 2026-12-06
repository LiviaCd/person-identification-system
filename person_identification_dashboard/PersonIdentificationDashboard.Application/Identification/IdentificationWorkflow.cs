using PersonIdentificationDashboard.Application.Common.Exceptions;
using PersonIdentificationDashboard.Application.Common.Interfaces;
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
    IDateTimeProvider dateTimeProvider)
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

        return new IdentificationResultDto(match.IsMatch, match.PersonId, matchedPersonName, match.Confidence);
    }
}
