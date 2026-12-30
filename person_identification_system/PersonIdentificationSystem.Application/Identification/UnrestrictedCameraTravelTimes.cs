using PersonIdentificationSystem.Domain.Tracing;

namespace PersonIdentificationSystem.Application.Identification;

/// <summary>
/// Used until the real distances between cameras are configured: any move between cameras is
/// allowed, so the plausibility check drops nothing.
/// </summary>
public sealed class UnrestrictedCameraTravelTimes : ICameraTravelTimes
{
    public TimeSpan MinimumBetween(string fromCamera, string toCamera) => TimeSpan.Zero;
}
