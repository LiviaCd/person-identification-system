using PersonIdentificationSystem.Domain.Common;
using PersonIdentificationSystem.Domain.Exceptions;

namespace PersonIdentificationSystem.Domain.Users;

/// <summary>An account of someone working for an institution.</summary>
public sealed class User : Entity
{
    private const int MaxFailedSignIns = 5;
    private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(5);

    /// <summary>Empty for a platform administrator, who belongs to no organization.</summary>
    public Guid OrganizationId { get; private set; }

    public string UserName { get; private set; }

    public string Institution { get; private set; }

    public UserRole Role { get; private set; }

    public string PasswordHash { get; private set; } = string.Empty;

    public bool IsActive { get; private set; } = true;

    /// <summary>Changes whenever existing sign-ins must stop being accepted.</summary>
    public Guid SecurityStamp { get; private set; } = Guid.NewGuid();

    public int FailedSignInCount { get; private set; }

    public DateTimeOffset? LockedUntilUtc { get; private set; }

    public DateTimeOffset CreatedAtUtc { get; private set; }

    private User(string userName, string institution, UserRole role, DateTimeOffset createdAtUtc)
    {
        UserName = userName;
        Institution = institution;
        Role = role;
        CreatedAtUtc = createdAtUtc;
    }

    /// <summary>Required by EF Core materialization.</summary>
    private User()
    {
        UserName = string.Empty;
        Institution = string.Empty;
    }

    /// <summary>User names are compared without regard to case.</summary>
    public static string Normalize(string userName) => userName.Trim().ToLowerInvariant();

    public static User Create(string userName, string institution, UserRole role, DateTimeOffset nowUtc)
    {
        if (string.IsNullOrWhiteSpace(userName))
        {
            throw new DomainException("A user requires a user name.");
        }

        if (string.IsNullOrWhiteSpace(institution))
        {
            throw new DomainException("A user requires an institution.");
        }

        if (!Enum.IsDefined(role))
        {
            throw new DomainException("Unknown role.");
        }

        return new User(Normalize(userName), institution.Trim(), role, nowUtc);
    }

    public void AssignTo(Guid organizationId) =>
        OrganizationId = Role == UserRole.PlatformAdministrator ? Guid.Empty : organizationId;

    /// <summary>Takes the account out of its organization. Its sign-ins stop being accepted.</summary>
    public void MakePlatformAdministrator()
    {
        Role = UserRole.PlatformAdministrator;
        OrganizationId = Guid.Empty;
        SecurityStamp = Guid.NewGuid();
    }

    public void SetPasswordHash(string passwordHash)
    {
        PasswordHash = passwordHash;
        SecurityStamp = Guid.NewGuid();
    }

    public void SetActive(bool isActive)
    {
        IsActive = isActive;
        SecurityStamp = Guid.NewGuid();
        FailedSignInCount = 0;
        LockedUntilUtc = null;
    }

    public bool IsLockedOut(DateTimeOffset nowUtc) => LockedUntilUtc > nowUtc;

    public void RecordFailedSignIn(DateTimeOffset nowUtc)
    {
        if (++FailedSignInCount >= MaxFailedSignIns)
        {
            LockedUntilUtc = nowUtc + LockoutDuration;
            FailedSignInCount = 0;
        }
    }

    public void RecordSuccessfulSignIn()
    {
        FailedSignInCount = 0;
        LockedUntilUtc = null;
    }
}
