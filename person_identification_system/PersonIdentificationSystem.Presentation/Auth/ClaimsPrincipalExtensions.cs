using System.Security.Claims;
using PersonIdentificationSystem.Domain.Organizations;

namespace PersonIdentificationSystem.Presentation.Auth;

public static class ClaimsPrincipalExtensions
{
    public static bool IsAccessControl(this ClaimsPrincipal user) =>
        user.HasClaim(OrganizationModeClaim.Type, nameof(OrganizationMode.AccessControl));

    public static bool IsPublicSafety(this ClaimsPrincipal user) =>
        user.HasClaim(OrganizationModeClaim.Type, nameof(OrganizationMode.PublicSafety));
}
