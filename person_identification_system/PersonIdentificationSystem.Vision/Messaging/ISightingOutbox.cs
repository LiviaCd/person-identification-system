using PersonIdentificationSystem.Contracts.Vision;

namespace PersonIdentificationSystem.Vision.Messaging;

public interface ISightingOutbox
{
    /// <summary>Never waits for the broker.</summary>
    void Add(SightingRecorded sighting);
}
