using PersonIdentificationSystem.Domain.Organizations;
using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Caching.Memory;
using PersonIdentificationSystem.Application.Common.Interfaces;
using PersonIdentificationSystem.Domain.Common;
using PersonIdentificationSystem.Domain.Exceptions;
using PersonIdentificationSystem.Domain.Users;

namespace PersonIdentificationSystem.Presentation.Auth;

public sealed class AccountService(
    IUserRepository users,
    IOrganizationRepository organizations,
    IUnitOfWork unitOfWork,
    IDateTimeProvider clock,
    IMemoryCache cache,
    ILogger<AccountService> logger)
{
    public const int MinPasswordLength = 10;

    private const string StampClaim = "security_stamp";

    // The live page calls the server many times a second: do not read the account every time.
    private static readonly TimeSpan StampCacheDuration = TimeSpan.FromSeconds(30);

    private static readonly PasswordHasher<User> Hasher = new();

    // Checked for unknown user names, so that they take as long to reject as wrong passwords.
    private static readonly string DummyHash = Hasher.HashPassword(null!, Guid.NewGuid().ToString());

    /// <summary>Returns the signed-in identity, or null if the credentials are not accepted.</summary>
    public async Task<ClaimsPrincipal?> SignInAsync(string userName, string password, CancellationToken cancellationToken)
    {
        var user = await users.GetByUserNameAsync(userName, cancellationToken);
        var result = Hasher.VerifyHashedPassword(user!, user?.PasswordHash ?? DummyHash, password);
        var now = clock.UtcNow;

        if (user is null || !user.IsActive || user.IsLockedOut(now))
        {
            logger.LogWarning("Sign-in refused");
            return null;
        }

        if (result == PasswordVerificationResult.Failed)
        {
            user.RecordFailedSignIn(now);
            await unitOfWork.SaveChangesAsync(cancellationToken);
            logger.LogWarning("Sign-in failed for {UserName}", user.UserName);
            return null;
        }

        user.RecordSuccessfulSignIn();
        await unitOfWork.SaveChangesAsync(cancellationToken);
        logger.LogInformation("{UserName} signed in", user.UserName);

        var identity = new ClaimsIdentity(
            [
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Name, user.UserName),
                new Claim(ClaimTypes.Role, user.Role.ToString()),
                new Claim(StampClaim, user.SecurityStamp.ToString()),
            ],
            CookieAuthenticationDefaults.AuthenticationScheme);

        if (user.OrganizationId != Guid.Empty)
        {
            identity.AddClaim(new Claim(OrganizationClaim.Type, user.OrganizationId.ToString()));

            var organization = await organizations.GetByIdAsync(user.OrganizationId, cancellationToken);
            if (organization is not null)
            {
                identity.AddClaim(new Claim(OrganizationModeClaim.Type, organization.Mode.ToString()));
            }
        }

        return new ClaimsPrincipal(identity);
    }

    /// <summary>Whether a sign-in cookie still belongs to an active, unchanged account.</summary>
    public async Task<bool> IsStillValidAsync(ClaimsPrincipal principal, CancellationToken cancellationToken)
    {
        // A cookie from before there were organizations and modes has no claims for them: sign in again.
        if (!Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            || (!principal.IsInRole(nameof(UserRole.PlatformAdministrator)) && !(principal.HasClaim(c => c.Type == OrganizationClaim.Type) && principal.HasClaim(c => c.Type == OrganizationModeClaim.Type))))
        {
            return false;
        }

        var stamp = await cache.GetOrCreateAsync(CacheKey(id), async entry =>
        {
            entry.AbsoluteExpirationRelativeToNow = StampCacheDuration;
            var user = await users.GetByIdAsync(id, cancellationToken);
            return user is { IsActive: true } ? user.SecurityStamp.ToString() : null;
        });

        return stamp is not null && stamp == principal.FindFirstValue(StampClaim);
    }

    public async Task CreateAsync(
        string userName, string password, string institution, UserRole role, Guid organizationId, CancellationToken cancellationToken)
    {
        if (password.Length < MinPasswordLength)
        {
            throw new DomainException($"The password needs at least {MinPasswordLength} characters.");
        }

        var user = User.Create(userName, institution, role, clock.UtcNow);
        if (await users.GetByUserNameAsync(user.UserName, cancellationToken) is not null)
        {
            throw new DomainException("That user name is already taken.");
        }

        user.AssignTo(organizationId);
        user.SetPasswordHash(Hasher.HashPassword(user, password));
        users.Add(user);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Account {UserName} created with role {Role}", user.UserName, user.Role);
    }

    public async Task SetActiveAsync(Guid id, bool isActive, Guid organizationId, CancellationToken cancellationToken)
    {
        var user = await users.GetByIdAsync(id, cancellationToken);
        if (user is null || user.OrganizationId != organizationId)
        {
            throw new DomainException("That account does not exist.");
        }

        user.SetActive(isActive);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        cache.Remove(CacheKey(id));
        logger.LogInformation("Account {UserName} active: {IsActive}", user.UserName, isActive);
    }

    /// <summary>
    /// Makes sure the "admin" account manages the platform: creates it from configuration, or moves the one
    /// that administered the first organization.
    /// </summary>
    public async Task EnsureAdministratorAsync(IConfiguration configuration, CancellationToken cancellationToken)
    {
        var userName = configuration["Auth:AdminUserName"] ?? "admin";
        var existing = await users.GetByUserNameAsync(User.Normalize(userName), cancellationToken);
        if (existing is { Role: UserRole.Administrator } && existing.OrganizationId == Organization.DefaultId)
        {
            existing.MakePlatformAdministrator();
            await unitOfWork.SaveChangesAsync(cancellationToken);
            logger.LogInformation("Account {UserName} now administers the platform", existing.UserName);
            return;
        }

        if (await users.AnyWithRoleAsync(UserRole.PlatformAdministrator, cancellationToken))
        {
            return;
        }

        var password = configuration["Auth:AdminPassword"];
        if (existing is not null || string.IsNullOrEmpty(password) || password.Length < MinPasswordLength)
        {
            logger.LogWarning(
                "No administrator exists. Set Auth:AdminPassword (at least {Length} characters) for an unused user name and restart",
                MinPasswordLength);
            return;
        }

        await CreateAsync(userName, password, "Platform", UserRole.PlatformAdministrator, Guid.Empty, cancellationToken);
    }

    private static string CacheKey(Guid id) => $"security-stamp:{id}";
}
