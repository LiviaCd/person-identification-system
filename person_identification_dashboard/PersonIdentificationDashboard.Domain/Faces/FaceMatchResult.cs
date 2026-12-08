namespace PersonIdentificationDashboard.Domain.Faces;

public readonly record struct FaceMatchResult(Guid? PersonId, double Confidence)
{
    public bool IsMatch => PersonId is not null;
}
