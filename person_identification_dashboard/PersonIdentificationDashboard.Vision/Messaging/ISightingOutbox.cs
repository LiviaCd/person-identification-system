using PersonIdentificationDashboard.Contracts.Vision;

namespace PersonIdentificationDashboard.Vision.Messaging;

public interface ISightingOutbox
{
    /// <summary>Never waits for the broker.</summary>
    void Add(SightingRecorded sighting);
}
