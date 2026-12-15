namespace PersonIdentificationDashboard.Application.Identification.Queries.GetIdentificationActivity;

public sealed record DailyActivityDto(DateOnly Date, int Matched, int NoMatch)
{
    public int Total => Matched + NoMatch;
}
