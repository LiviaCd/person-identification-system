namespace PersonIdentificationSystem.Presentation.Auth;

/// <summary>The mode never changes, so it can be kept in the sign-in cookie.</summary>
public static class OrganizationModeClaim
{
    public const string Type = "organization_mode";
}
