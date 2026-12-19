namespace PersonIdentificationDashboard.Contracts.Recognition;

/// <summary>Changes Recognition must hear about even if it is down. Saved with the caller's other changes.</summary>
public interface IRecognitionOutbox
{
    void RemovePerson(Guid personId);
}
