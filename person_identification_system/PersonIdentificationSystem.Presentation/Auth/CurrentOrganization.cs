using PersonIdentificationSystem.Application.Common.Interfaces;

namespace PersonIdentificationSystem.Presentation.Auth;

/// <summary>The organization of the signed-in user, or the one a background worker or Vision named.</summary>
public sealed class CurrentOrganization(IHttpContextAccessor http) : ICurrentOrganization
{
    private Guid? _named;

    public Guid? Id =>
        _named ?? (Guid.TryParse(http.HttpContext?.User.FindFirst(OrganizationClaim.Type)?.Value, out var id) ? id : null);

    public void Use(Guid organizationId) => _named = organizationId;
}
