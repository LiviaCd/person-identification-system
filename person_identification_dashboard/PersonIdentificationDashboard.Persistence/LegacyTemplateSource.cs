using System.Text.Json;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using PersonIdentificationDashboard.Contracts.Recognition;

namespace PersonIdentificationDashboard.Persistence;

/// <summary>
/// Reads the FaceTemplates table the Dashboard used before Recognition had its own database. The
/// table is kept, so nothing is lost if the copy has to be repeated; deleting a person still empties
/// their rows through its foreign key.
/// </summary>
public sealed class LegacyTemplateSource(AppDbContext dbContext) : ILegacyTemplateSource
{
    public async Task<IReadOnlyList<ImportedTemplate>> ReadAsync(CancellationToken cancellationToken)
    {
        var rows = await dbContext.Database
            .SqlQuery<Row>($"SELECT Id, PersonId, Embedding, CreatedAtUtc, Thumbnail FROM FaceTemplates")
            .ToListAsync(cancellationToken);

        var time = new DateTimeOffsetToBinaryConverter();
        return rows
            .Select(r => new ImportedTemplate(
                r.Id, r.PersonId, JsonSerializer.Deserialize<float[]>(r.Embedding)!,
                (DateTimeOffset)time.ConvertFromProvider(r.CreatedAtUtc)!, r.Thumbnail))
            .ToList();
    }

    private sealed class Row
    {
        public Guid Id { get; set; }
        public Guid PersonId { get; set; }
        public string Embedding { get; set; } = string.Empty;
        public long CreatedAtUtc { get; set; }
        public byte[]? Thumbnail { get; set; }
    }
}
