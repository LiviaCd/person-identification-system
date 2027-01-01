using PersonIdentificationSystem.Inference;
using PersonIdentificationSystem.Contracts.Recognition;
using PersonIdentificationSystem.Domain.Common;
using PersonIdentificationSystem.Domain.Faces;

namespace PersonIdentificationSystem.Recognition;

public sealed class RecognitionService(
    IFaceEmbedder embedder,
    IFaceTemplateRepository templates,
    IUnitOfWork unitOfWork,
    TimeProvider clock)
{
    public async Task<FaceMatch> IdentifyAsync(Guid organizationId, RawImageFrame frame, DetectedFace face, CancellationToken cancellationToken)
    {
        var embedding = await embedder.GenerateEmbeddingAsync(frame, face, cancellationToken);

        // The embedding does not observe the token. If the session was stopped meanwhile, quit here:
        // opening a database connection with a cancelled token makes EF Core log an error.
        cancellationToken.ThrowIfCancellationRequested();

        return await MatchAsync(organizationId, embedding, cancellationToken);
    }

    public async Task<FaceMatch?> IdentifyPhotoAsync(Guid organizationId, Stream photo, CancellationToken cancellationToken)
    {
        var extraction = await embedder.ExtractEmbeddingAsync(photo, cancellationToken);
        return extraction.FaceDetected ? await MatchAsync(organizationId, extraction.Embedding!, cancellationToken) : null;
    }

    public async Task<EnrolledFace?> EnrollAsync(Guid organizationId, Guid personId, Stream photo, CancellationToken cancellationToken)
    {
        var extraction = await embedder.ExtractEmbeddingAsync(photo, cancellationToken);
        if (!extraction.FaceDetected)
        {
            return null;
        }

        var template = FaceTemplate.Create(
            organizationId, personId, FaceEmbedding.Create(extraction.Embedding!), clock.GetUtcNow(), extraction.Thumbnail);
        templates.Add(template);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return ToEnrolledFace(template);
    }

    public async Task<IReadOnlyList<EnrolledFace>> GetFacesAsync(
        Guid organizationId, IReadOnlyCollection<Guid> personIds, CancellationToken cancellationToken) =>
        (await templates.GetByPersonsAsync(organizationId, personIds, cancellationToken)).Select(ToEnrolledFace).ToList();

    public async Task RemoveFaceAsync(Guid organizationId, Guid personId, Guid templateId, CancellationToken cancellationToken)
    {
        // Looked up among this person's faces, so an id of someone else's face deletes nothing.
        var templatesOfPerson = await templates.GetByPersonsAsync(organizationId, [personId], cancellationToken);
        if (templatesOfPerson.FirstOrDefault(t => t.Id == templateId) is { } template)
        {
            templates.Remove(template);
            await unitOfWork.SaveChangesAsync(cancellationToken);
        }
    }

    public async Task RemovePersonAsync(Guid organizationId, Guid personId, CancellationToken cancellationToken)
    {
        foreach (var template in await templates.GetByPersonsAsync(organizationId, [personId], cancellationToken))
        {
            templates.Remove(template);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task<FaceMatch> MatchAsync(Guid organizationId, float[] embedding, CancellationToken cancellationToken)
    {
        var match = FaceMatcher.FindBestMatch(
            FaceEmbedding.Create(embedding), await templates.GetAllAsync(organizationId, cancellationToken));
        return new FaceMatch(match.PersonId, match.Confidence);
    }

    private static EnrolledFace ToEnrolledFace(FaceTemplate template) =>
        new(template.Id, template.PersonId, template.CreatedAtUtc, template.Thumbnail);
}
