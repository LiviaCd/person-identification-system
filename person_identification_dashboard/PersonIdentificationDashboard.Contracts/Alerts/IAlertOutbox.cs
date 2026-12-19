namespace PersonIdentificationDashboard.Contracts.Alerts;

/// <summary>Messages on their way to Alerts. Adding one never waits for the broker.</summary>
public interface IAlertOutbox
{
    void Add(AlertSighting sighting);

    void Add(PersonDeleted deleted);
}
