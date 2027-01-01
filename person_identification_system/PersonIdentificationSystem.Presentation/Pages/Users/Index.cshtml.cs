using PersonIdentificationSystem.Application.Common.Interfaces;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PersonIdentificationSystem.Domain.Exceptions;
using PersonIdentificationSystem.Domain.Users;
using PersonIdentificationSystem.Presentation.Auth;

namespace PersonIdentificationSystem.Presentation.Pages.Users;

public sealed class IndexModel(AccountService accounts, IUserRepository users, ICurrentOrganization organization) : PageModel
{
    [BindProperty]
    public NewUserInput NewUser { get; set; } = new();

    public IReadOnlyList<User> Accounts { get; private set; } = [];

    public Guid CurrentUserId => Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

    public Task OnGetAsync(CancellationToken cancellationToken) => LoadAsync(cancellationToken);

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        // Platform administrators are not made by the administrator of an organization.
        if (NewUser.Role == UserRole.PlatformAdministrator)
        {
            return Forbid();
        }

        if (ModelState.IsValid)
        {
            try
            {
                await accounts.CreateAsync(
                    NewUser.UserName, NewUser.Password, NewUser.Institution, NewUser.Role, organization.Id!.Value, cancellationToken);
                return RedirectToPage();
            }
            catch (DomainException ex)
            {
                ModelState.AddModelError(string.Empty, ex.Message);
            }
        }

        await LoadAsync(cancellationToken);
        return Page();
    }

    public async Task<IActionResult> OnPostSetActiveAsync(Guid id, bool isActive, CancellationToken cancellationToken)
    {
        // An administrator cannot lock themselves out.
        if (id != CurrentUserId)
        {
            await accounts.SetActiveAsync(id, isActive, organization.Id!.Value, cancellationToken);
        }

        return RedirectToPage();
    }

    private async Task LoadAsync(CancellationToken cancellationToken) =>
        Accounts = await users.GetAllAsync(organization.Id!.Value, cancellationToken);

    public sealed class NewUserInput
    {
        [Required, StringLength(50), Display(Name = "User name")]
        public string UserName { get; set; } = string.Empty;

        [Required, StringLength(200, MinimumLength = AccountService.MinPasswordLength), DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;

        [Required, StringLength(200)]
        public string Institution { get; set; } = string.Empty;

        public UserRole Role { get; set; } = UserRole.CameraOperator;
    }
}
