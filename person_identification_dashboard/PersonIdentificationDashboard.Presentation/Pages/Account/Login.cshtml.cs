using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PersonIdentificationDashboard.Presentation.Auth;

namespace PersonIdentificationDashboard.Presentation.Pages.Account;

public sealed class LoginModel(AccountService accounts) : PageModel
{
    [BindProperty, Required, StringLength(50)]
    public string UserName { get; set; } = string.Empty;

    [BindProperty, Required, StringLength(200), DataType(DataType.Password)]
    public string Password { get; set; } = string.Empty;

    public string? ErrorMessage { get; private set; }

    public void OnGet()
    {
    }

    public async Task<IActionResult> OnPostAsync(string? returnUrl, CancellationToken cancellationToken)
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        var principal = await accounts.SignInAsync(UserName, Password, cancellationToken);
        if (principal is null)
        {
            ErrorMessage = "Sign-in failed. After several wrong passwords an account is locked for a few minutes.";
            return Page();
        }

        await HttpContext.SignInAsync(principal);
        return LocalRedirect(Url.IsLocalUrl(returnUrl) ? returnUrl : "/");
    }
}
