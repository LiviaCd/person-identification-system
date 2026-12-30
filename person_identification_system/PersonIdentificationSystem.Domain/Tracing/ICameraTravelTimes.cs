namespace PersonIdentificationSystem.Domain.Tracing;

/// <summary>Knows how fast a person can get from one camera to another.</summary>
public interface ICameraTravelTimes
{
    /// <summary>The shortest realistic time between two cameras; <see cref="TimeSpan.Zero"/> when unknown.</summary>
    TimeSpan MinimumBetween(string fromCamera, string toCamera);
}
