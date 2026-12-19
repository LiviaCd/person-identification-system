using PersonIdentificationDashboard.Inference;
using PersonIdentificationDashboard.Contracts.Recognition;
using PersonIdentificationDashboard.Domain.Common;
using PersonIdentificationDashboard.Domain.Faces;

namespace PersonIdentificationDashboard.Recognition;

public sealed class RecognitionService(
    IFaceEmbedder embedder,
    IFaceTemplateRepository templates,
    IUnitOfWork unitOfWork,
    TimeProvider clock) : IRecognitionService
{
    public async Task<FaceMatch> IdentifyAsync(RawImageFrame frame, DetectedFace face, CancellationToken cancellationToken)
    {
        var embedding = await embedder.GenerateEmbeddingAsync(frame, face, cancellationToken);

        // The embedding does not observe the token. If the session was stopped meanwhile, quit here:
        // opening a database connection with a cancelled token makes EF Core log an error.
        cancellationToken.ThrowIfCancellationRequested();

        return await MatchAsync(embedding, cancellationToken);
    }

    public async Task<FaceMatch?> IdentifyPhotoAsync(Stream photo, CancellationToken cancellationToken)
    {
        var extraction = await embedder.ExtractEmbeddingAsync(photo, cancellationToken);
        return extraction.FaceDetected ? await MatchAsync(extraction.Embedding!, cancellationToken) : null;
    }

    public async Task<EnrolledFace?> EnrollAsync(Guid personId, Stream photo, CancellationToken cancellationToken)
    {
        var extraction = await embedder.ExtractEmbeddingAsync(photo, cancellationToken);
        if (!extraction.FaceDetected)
        {
            return null;
        }

        var template = FaceTemplate.Create(
            personId, FaceEmbedding.Create(extraction.Embedding!), clock.GetUtcNow(), extraction.Thumbnail);
        templates.Add(template);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        return ToEnrolledFace(template);
    }

    public async Task<IReadOnlyList<EnrolledFace>> GetFacesAsync(
        IReadOnlyCollection<Guid> personIds, CancellationToken cancellationToken) =>
        (await templates.GetByPersonsAsync(personIds, cancellationToken)).Select(ToEnrolledFace).ToList();

    public async Task RemovePersonAsync(Guid personId, CancellationToken cancellationToken)
    {
        foreach (var template in await templates.GetByPersonsAsync([personId], cancellationToken))
        {
            templates.Remove(template);
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Adds the templates not already here, so it is safe to repeat.</summary>
    public async Task ImportAsync(IReadOnlyList<ImportedTemplate> imported, CancellationToken cancellationToken)
    {
        var personIds = imported.Select(t => t.PersonId).Distinct().ToList();
        var known = (await templates.GetByPersonsAsync(personIds, cancellationToken)).Select(t => t.Id).ToHashSet();
        foreach (var t in imported.Where(t => !known.Contains(t.Id)))
        {
            templates.Add(FaceTemplate.Restore(t.Id, t.PersonId, t.Embedding, t.CreatedAtUtc, t.Thumbnail));
        }

        await unitOfWork.SaveChangesAsync(cancellationToken);
    }

    private async Task<FaceMatch> MatchAsync(float[] embedding, CancellationToken cancellationToken)
    {
        var match = FaceMatcher.FindBestMatch(
            FaceEmbedding.Create(embedding), await templates.GetAllAsync(cancellationToken));
        return new FaceMatch(match.PersonId, match.Confidence);
    }

    private static EnrolledFace ToEnrolledFace(FaceTemplate template) =>
        new(template.Id, template.PersonId, template.CreatedAtUtc, template.Thumbnail);
}
