using MediatR;

namespace PersonIdentificationDashboard.Application.Identification.Queries.GetIdentificationActivity;

/// <summary>
/// Counts attempts per day over the last <paramref name="Days"/> days (today included) and
/// groups their confidence values. Days start and end in <paramref name="TimeZone"/>.
/// </summary>
public sealed record GetIdentificationActivityQuery(int Days, TimeZoneInfo TimeZone)
    : IRequest<IdentificationActivityDto>;
