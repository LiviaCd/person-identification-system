using PersonIdentificationSystem.Domain.Organizations;
using Microsoft.EntityFrameworkCore;
using PersonIdentificationSystem.Contracts.Alerts;

namespace PersonIdentificationSystem.Alerts;

public sealed class AlertRepository(AlertsDbContext db)
{
    private const int Shown = 200;

    // Sightings closer together than this belong to the same alert.
    private static readonly TimeSpan SameAlert = TimeSpan.FromMinutes(5);

    public async Task RecordAsync(AlertSighting sighting, CancellationToken cancellationToken)
    {
        var person = sighting.Person;
        // A message sent before there were organizations has none.
        var organizationId = sighting.OrganizationId == Guid.Empty ? Organization.DefaultId : sighting.OrganizationId;
        var at = ToDatabaseTime(person.At);
        foreach (var activeCase in sighting.Cases)
        {
            var alert = await db.Alerts
                .Where(a => a.CaseId == activeCase.CaseId && a.Source == person.Source && a.Camera == person.Camera)
                .OrderByDescending(a => a.LastSeenAt)
                .FirstOrDefaultAsync(cancellationToken);

            // The broker may deliver a message twice: the same moment is not a new sighting.
            if (alert?.LastSeenAt == at)
            {
                continue;
            }

            if (alert is not null && at - alert.LastSeenAt < SameAlert)
            {
                alert.Confidence = Math.Max(alert.Confidence, person.Confidence);
                alert.LastSeenAt = at;
                alert.Sightings++;
                continue;
            }

            db.Alerts.Add(new StoredAlert
            {
                OrganizationId = organizationId,
                CaseId = activeCase.CaseId,
                Type = activeCase.Type,
                ReferenceNumber = activeCase.ReferenceNumber,
                PersonId = person.PersonId,
                FullName = person.FullName,
                Confidence = person.Confidence,
                Source = person.Source,
                Camera = person.Camera,
                FirstSeenAt = at,
                LastSeenAt = at,
                Sightings = 1,
            });
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// PostgreSQL keeps UTC times to the microsecond, finer ticks are dropped. Doing the same here
    /// keeps a redelivered message equal to the alert it already created.
    /// </summary>
    private static DateTimeOffset ToDatabaseTime(DateTimeOffset time)
    {
        var utc = time.UtcDateTime;
        return new DateTimeOffset(utc.Ticks - utc.Ticks % 10, TimeSpan.Zero);
    }

    public Task DeletePersonAsync(Guid personId, CancellationToken cancellationToken) =>
        db.Alerts.Where(a => a.PersonId == personId).ExecuteDeleteAsync(cancellationToken);

    /// <summary>The alerts, most recently seen first.</summary>
    public async Task<IReadOnlyList<CaseAlert>> LatestAsync(Guid organizationId, CancellationToken cancellationToken) =>
        await db.Alerts
            .AsNoTracking()
            .Where(a => a.OrganizationId == organizationId)
            .OrderByDescending(a => a.LastSeenAt)
            .Take(Shown)
            .Select(a => new CaseAlert(
                a.CaseId, a.Type, a.ReferenceNumber, a.PersonId, a.FullName, a.Confidence, a.Source,
                a.FirstSeenAt, a.LastSeenAt, a.Sightings, a.Camera))
            .ToListAsync(cancellationToken);
}
