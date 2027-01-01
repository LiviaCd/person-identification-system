using PersonIdentificationSystem.Domain.Users;
using Xunit;

namespace PersonIdentificationSystem.Tests;

public sealed class UserTests
{
    private static readonly DateTimeOffset Now = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    private static User NewUser() => User.Create("  Ofiter.Pop ", "Police", UserRole.Police, Now);

    [Fact]
    public void UserNamesAreNormalized() => Assert.Equal("ofiter.pop", NewUser().UserName);

    [Fact]
    public void FiveWrongPasswordsLockTheAccountForAWhile()
    {
        var user = NewUser();
        for (var i = 0; i < 4; i++)
        {
            user.RecordFailedSignIn(Now);
        }

        Assert.False(user.IsLockedOut(Now));
        user.RecordFailedSignIn(Now);

        Assert.True(user.IsLockedOut(Now));
        Assert.False(user.IsLockedOut(Now.AddMinutes(6)));
    }

    [Fact]
    public void AnAccountMadePlatformAdministratorLeavesItsOrganization()
    {
        var user = NewUser();
        user.AssignTo(Guid.NewGuid());
        var stamp = user.SecurityStamp;

        user.MakePlatformAdministrator();

        Assert.Equal(UserRole.PlatformAdministrator, user.Role);
        Assert.Equal(Guid.Empty, user.OrganizationId);
        Assert.NotEqual(stamp, user.SecurityStamp);
    }

    [Fact]
    public void DisablingAnAccountInvalidatesItsSignIns()
    {
        var user = NewUser();
        var stamp = user.SecurityStamp;

        user.SetActive(false);

        Assert.False(user.IsActive);
        Assert.NotEqual(stamp, user.SecurityStamp);
    }
}
