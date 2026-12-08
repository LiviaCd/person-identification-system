using System.Security.Claims;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Caching.Memory;
using PersonIdentificationDashboard.Application.Common.Interfaces;
using PersonIdentificationDashboard.Domain.Common;
using PersonIdentificationDashboard.Domain.Exceptions;
using PersonIdentificationDashboard.Domain.Users;

namespace PersonIdentificationDashboard.Presentation.Auth;

public sealed class AccountService(
    IUserRepository users,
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

        return new ClaimsPrincipal(identity);
    }

    /// <summary>Whether a sign-in cookie still belongs to an active, unchanged account.</summary>
    public async Task<bool> IsStillValidAsync(ClaimsPrincipal principal, CancellationToken cancellationToken)
    {
        if (!Guid.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id))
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
        string userName, string password, string institution, UserRole role, CancellationToken cancellationToken)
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

        user.SetPasswordHash(Hasher.HashPassword(user, password));
        users.Add(user);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Account {UserName} created with role {Role}", user.UserName, user.Role);
    }

    public async Task SetActiveAsync(Guid id, bool isActive, CancellationToken cancellationToken)
    {
        var user = await users.GetByIdAsync(id, cancellationToken)
            ?? throw new DomainException("That account does not exist.");

        user.SetActive(isActive);
        await unitOfWork.SaveChangesAsync(cancellationToken);
        cache.Remove(CacheKey(id));
        logger.LogInformation("Account {UserName} active: {IsActive}", user.UserName, isActive);
    }

    /// <summary>Creates the first administrator from configuration, if there are no accounts.</summary>
    public async Task EnsureAdministratorAsync(IConfiguration configuration, CancellationToken cancellationToken)
    {
        if (await users.AnyAsync(cancellationToken))
        {
            return;
        }

        var password = configuration["Auth:AdminPassword"];
        if (string.IsNullOrEmpty(password) || password.Length < MinPasswordLength)
        {
            logger.LogWarning(
                "No accounts exist and nobody can sign in. Set Auth:AdminPassword (at least {Length} characters) and restart",
                MinPasswordLength);
            return;
        }

        await CreateAsync(
            configuration["Auth:AdminUserName"] ?? "admin", password, "System", UserRole.Administrator, cancellationToken);
    }

    private static string CacheKey(Guid id) => $"security-stamp:{id}";
}
