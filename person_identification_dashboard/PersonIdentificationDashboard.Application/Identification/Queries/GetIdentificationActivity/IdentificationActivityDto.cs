namespace PersonIdentificationDashboard.Application.Identification.Queries.GetIdentificationActivity;

public sealed record IdentificationActivityDto(
    IReadOnlyList<DailyActivityDto> Days,
    IReadOnlyList<ConfidenceBinDto> ConfidenceBins,
    double MatchThreshold)
{
    public int Total => Days.Sum(d => d.Total);

    public int Matched => Days.Sum(d => d.Matched);
}
