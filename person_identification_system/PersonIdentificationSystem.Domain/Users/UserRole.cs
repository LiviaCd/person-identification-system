namespace PersonIdentificationSystem.Domain.Users;

public enum UserRole
{
    Administrator = 1,
    Police = 2,
    MissingPersonsOrganization = 3,
    CameraOperator = 4,

    /// <summary>Creates organizations. Sees no persons, cameras or history.</summary>
    PlatformAdministrator = 5,
}
