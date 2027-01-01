using PersonIdentificationSystem.Domain.Users;

namespace PersonIdentificationSystem.Presentation.Auth;

public static class Policies
{
    /// <summary>
    /// Persons, identification, live video and history. Police and administrators, until each role can be
    /// shown its own view of the data.
    /// </summary>
    public const string Biometrics = nameof(Biometrics);

    /// <summary>The accounts and cameras of one organization.</summary>
    public const string Administration = nameof(Administration);

    /// <summary>Organizations, and the server logs, which cover all of them.</summary>
    public const string PlatformAdministration = nameof(PlatformAdministration);

    public static string DisplayName(UserRole role) => role switch
    {
        UserRole.Administrator => "Company administrator",
        UserRole.Police => "Police",
        UserRole.MissingPersonsOrganization => "Missing persons organization",
        UserRole.CameraOperator => "Camera operator",
        UserRole.PlatformAdministrator => "Administrator",
        _ => role.ToString(),
    };
}
