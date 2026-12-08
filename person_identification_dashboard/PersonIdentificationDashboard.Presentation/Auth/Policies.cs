using PersonIdentificationDashboard.Domain.Users;

namespace PersonIdentificationDashboard.Presentation.Auth;

public static class Policies
{
    /// <summary>
    /// Persons, identification, live video and history. Police and administrators, until each role can be
    /// shown its own view of the data.
    /// </summary>
    public const string Biometrics = nameof(Biometrics);

    /// <summary>Accounts and server logs.</summary>
    public const string Administration = nameof(Administration);

    public static string DisplayName(UserRole role) => role switch
    {
        UserRole.Administrator => "Administrator",
        UserRole.Police => "Police",
        UserRole.MissingPersonsOrganization => "Missing persons organization",
        UserRole.CameraOperator => "Camera operator",
        _ => role.ToString(),
    };
}
