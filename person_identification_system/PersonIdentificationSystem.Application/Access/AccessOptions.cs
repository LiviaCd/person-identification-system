namespace PersonIdentificationSystem.Application.Access;

public sealed class AccessOptions
{
    /// <summary>
    /// How sure a match must be to let someone in: stricter than for naming them. A starting value, to be
    /// adjusted after trying it on the real cameras.
    /// </summary>
    public double MinimumConfidence { get; init; } = 0.5;
}
