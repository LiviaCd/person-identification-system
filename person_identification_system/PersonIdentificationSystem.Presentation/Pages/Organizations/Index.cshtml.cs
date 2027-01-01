using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PersonIdentificationSystem.Application.Common.Interfaces;
using PersonIdentificationSystem.Domain.Exceptions;
using PersonIdentificationSystem.Domain.Organizations;
using PersonIdentificationSystem.Domain.Users;
using PersonIdentificationSystem.Presentation.Auth;

namespace PersonIdentificationSystem.Presentation.Pages.Organizations;

public sealed class IndexModel(IOrganizationRepository organizations, AccountService accounts, IDateTimeProvider clock) : PageModel
{
    [BindProperty]
    public NewOrganizationInput NewOrganization { get; set; } = new();

    [BindProperty]
    public NewAdministratorInput NewAdministrator { get; set; } = new();

    public IReadOnlyList<Organization> All { get; private set; } = [];

    [TempData]
    public string? SuccessMessage { get; set; }

    public Task OnGetAsync(CancellationToken cancellationToken) => LoadAsync(cancellationToken);

    public async Task<IActionResult> OnPostAsync(CancellationToken cancellationToken)
    {
        // The page has two forms: check only the one that was sent.
        ModelState.Clear();
        if (TryValidateModel(NewOrganization, nameof(NewOrganization)))
        {
            try
            {
                if (await organizations.NameExistsAsync(NewOrganization.Name, cancellationToken))
                {
                    throw new DomainException("An organization with that name already exists.");
                }

                var organization = Organization.Create(NewOrganization.Name, NewOrganization.Mode, clock.UtcNow);
                organizations.Add(organization);

                // Saves both at once: if the account is refused, there is no organization either.
                await accounts.CreateAsync(
                    NewOrganization.UserName, NewOrganization.Password, organization.Name,
                    UserRole.Administrator, organization.Id, cancellationToken);

                SuccessMessage = $"\"{organization.Name}\" was created.";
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

    public async Task<IActionResult> OnPostAdministratorAsync(CancellationToken cancellationToken)
    {
        ModelState.Clear();
        if (TryValidateModel(NewAdministrator, nameof(NewAdministrator)))
        {
            try
            {
                var organization = await organizations.GetByIdAsync(NewAdministrator.OrganizationId, cancellationToken)
                    ?? throw new DomainException("That organization does not exist.");

                await accounts.CreateAsync(
                    NewAdministrator.UserName, NewAdministrator.Password, organization.Name,
                    UserRole.Administrator, organization.Id, cancellationToken);

                SuccessMessage = $"A company administrator was added to \"{organization.Name}\".";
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

    private async Task LoadAsync(CancellationToken cancellationToken) =>
        All = await organizations.GetAllAsync(cancellationToken);

    public sealed class NewOrganizationInput
    {
        [Required, StringLength(Organization.MaxName)]
        public string Name { get; set; } = string.Empty;

        public OrganizationMode Mode { get; set; } = OrganizationMode.AccessControl;

        [Required, StringLength(50), Display(Name = "Administrator user name")]
        public string UserName { get; set; } = string.Empty;

        [Required, StringLength(200, MinimumLength = AccountService.MinPasswordLength), DataType(DataType.Password), Display(Name = "Administrator password")]
        public string Password { get; set; } = string.Empty;
    }

    public sealed class NewAdministratorInput
    {
        [Display(Name = "Organization")]
        public Guid OrganizationId { get; set; }

        [Required, StringLength(50), Display(Name = "User name")]
        public string UserName { get; set; } = string.Empty;

        [Required, StringLength(200, MinimumLength = AccountService.MinPasswordLength), DataType(DataType.Password)]
        public string Password { get; set; } = string.Empty;
    }
}
