using PersonIdentificationSystem.Application.Common.Interfaces;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using PersonIdentificationSystem.Domain.Users;

namespace PersonIdentificationSystem.Presentation.Auth;

public static class AuthSetup
{
    public static IServiceCollection AddAccounts(this IServiceCollection services)
    {
        services.AddMemoryCache();
        services.AddScoped<AccountService>();
        services.AddHttpContextAccessor();
        services.AddScoped<ICurrentOrganization, CurrentOrganization>();

        services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.LoginPath = "/Account/Login";
                options.AccessDeniedPath = "/Account/Denied";
                options.ExpireTimeSpan = TimeSpan.FromHours(8);
                options.Cookie.HttpOnly = true;
                options.Cookie.SameSite = SameSiteMode.Strict;

                options.Events.OnValidatePrincipal = async context =>
                {
                    var accounts = context.HttpContext.RequestServices.GetRequiredService<AccountService>();
                    if (!await accounts.IsStillValidAsync(context.Principal!, context.HttpContext.RequestAborted))
                    {
                        context.RejectPrincipal();
                        await context.HttpContext.SignOutAsync();
                    }
                };

                // API callers get a status code instead of a redirect to a page.
                options.Events.OnRedirectToLogin = context => Redirect(context, StatusCodes.Status401Unauthorized);
                options.Events.OnRedirectToAccessDenied = context => Redirect(context, StatusCodes.Status403Forbidden);
            });

        services.AddAuthorizationBuilder()
            // Anything not explicitly opened requires a signed-in user.
            .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build())
            .AddPolicy(Policies.Biometrics, policy => policy.RequireRole(nameof(UserRole.Police), nameof(UserRole.Administrator)))
            .AddPolicy(Policies.Administration, policy => policy.RequireRole(nameof(UserRole.Administrator)))
            .AddPolicy(Policies.PublicSafety, policy => policy.RequireAssertion(c => c.User.IsPublicSafety()))
            .AddPolicy(Policies.AccessControl, policy => policy.RequireAssertion(c => c.User.IsAccessControl()))
            .AddPolicy(Policies.AccessLog, policy => policy.RequireRole(nameof(UserRole.Administrator), nameof(UserRole.CameraOperator)))
            .AddPolicy(Policies.PlatformAdministration, policy => policy.RequireRole(nameof(UserRole.PlatformAdministrator)));

        return services;
    }

    private static Task Redirect(RedirectContext<CookieAuthenticationOptions> context, int apiStatusCode)
    {
        if (context.Request.Path.StartsWithSegments("/api"))
        {
            context.Response.StatusCode = apiStatusCode;
        }
        else
        {
            context.Response.Redirect(context.RedirectUri);
        }

        return Task.CompletedTask;
    }
}
