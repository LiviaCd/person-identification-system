namespace PersonIdentificationDashboard.Application.Identification.Queries.GetIdentificationActivity;

/// <summary>Attempts whose confidence lies in [From, To), split by outcome. The last bin also holds 1.0.</summary>
public sealed record ConfidenceBinDto(double From, double To, int Matched, int NoMatch)
{
    public int Total => Matched + NoMatch;
}
