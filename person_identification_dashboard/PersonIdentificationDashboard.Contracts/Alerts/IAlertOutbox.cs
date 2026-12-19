namespace PersonIdentificationDashboard.Contracts.Alerts;

/// <summary>
/// Messages on their way to Alerts. Adding one only stages it: it is saved, and later sent, together
/// with the caller's other changes.
/// </summary>
public interface IAlertOutbox
{
    void Add(AlertSighting sighting);

    void Add(PersonDeleted deleted);
}
