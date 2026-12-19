using Microsoft.EntityFrameworkCore;
using PersonIdentificationDashboard.Contracts.Alerts;

namespace PersonIdentificationDashboard.Alerts;

public sealed class AlertRepository(AlertsDbContext db)
{
    private const int Shown = 200;

    // Sightings closer together than this belong to the same alert.
    private static readonly TimeSpan SameAlert = TimeSpan.FromMinutes(5);

    public async Task RecordAsync(AlertSighting sighting, CancellationToken cancellationToken)
    {
        var person = sighting.Person;
        foreach (var activeCase in sighting.Cases)
        {
            var alert = await db.Alerts
                .Where(a => a.CaseId == activeCase.CaseId && a.Source == person.Source && a.Camera == person.Camera)
                .OrderByDescending(a => a.LastSeenAt)
                .FirstOrDefaultAsync(cancellationToken);

            // The broker may deliver a message twice: the same moment is not a new sighting.
            if (alert?.LastSeenAt == person.At)
            {
                continue;
            }

            if (alert is not null && person.At - alert.LastSeenAt < SameAlert)
            {
                alert.Confidence = Math.Max(alert.Confidence, person.Confidence);
                alert.LastSeenAt = person.At;
                alert.Sightings++;
                continue;
            }

            db.Alerts.Add(new StoredAlert
            {
                CaseId = activeCase.CaseId,
                Type = activeCase.Type,
                ReferenceNumber = activeCase.ReferenceNumber,
                PersonId = person.PersonId,
                FullName = person.FullName,
                Confidence = person.Confidence,
                Source = person.Source,
                Camera = person.Camera,
                FirstSeenAt = person.At,
                LastSeenAt = person.At,
                Sightings = 1,
            });
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    public Task DeletePersonAsync(Guid personId, CancellationToken cancellationToken) =>
        db.Alerts.Where(a => a.PersonId == personId).ExecuteDeleteAsync(cancellationToken);

    /// <summary>The alerts, most recently seen first.</summary>
    public async Task<IReadOnlyList<CaseAlert>> LatestAsync(CancellationToken cancellationToken) =>
        await db.Alerts
            .AsNoTracking()
            .OrderByDescending(a => a.LastSeenAt)
            .Take(Shown)
            .Select(a => new CaseAlert(
                a.CaseId, a.Type, a.ReferenceNumber, a.PersonId, a.FullName, a.Confidence, a.Source,
                a.FirstSeenAt, a.LastSeenAt, a.Sightings, a.Camera))
            .ToListAsync(cancellationToken);
}
