using PersonIdentificationSystem.Application.Access;
using Microsoft.EntityFrameworkCore;
using PersonIdentificationSystem.Application;
using PersonIdentificationSystem.Infrastructure;
using PersonIdentificationSystem.Persistence;
using PersonIdentificationSystem.Presentation;
using PersonIdentificationSystem.Presentation.Auth;
using PersonIdentificationSystem.Presentation.Endpoints;
using PersonIdentificationSystem.Presentation.Logging;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddRazorPages(options =>
{
    foreach (var folder in new[] { "/Persons", "/Identify", "/Live", "/History", "/Trace", "/Cameras", "/Wall" })
    {
        options.Conventions.AuthorizeFolder(folder, Policies.Biometrics);
    }

    options.Conventions.AuthorizeFolder("/Alerts", Policies.PublicSafety);
    options.Conventions.AuthorizeFolder("/Zones", Policies.Administration);
    options.Conventions.AuthorizeFolder("/Zones", Policies.AccessControl);
    options.Conventions.AuthorizeFolder("/AccessLog", Policies.AccessControl);
    options.Conventions.AuthorizeFolder("/AccessLog", Policies.AccessLog);
    options.Conventions.AuthorizeFolder("/Users", Policies.Administration);
    options.Conventions.AuthorizeFolder("/Logs", Policies.PlatformAdministration);
    options.Conventions.AuthorizeFolder("/Organizations", Policies.PlatformAdministration);
    options.Conventions.AllowAnonymousToPage("/Account/Login");
    options.Conventions.AllowAnonymousToPage("/Error");
});
builder.Services.AddAccounts();

var logStore = new InMemoryLogStore();
builder.Logging.AddProvider(logStore);
builder.Services.AddSingleton(logStore);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddPersistence(builder.Configuration);
builder.Services.AddSingleton(new AccessOptions
{
    MinimumConfidence = builder.Configuration.GetValue("Access:MinimumConfidence", new AccessOptions().MinimumConfidence),
});

builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<ApiExceptionHandler>();

builder.Services.AddEndpointsApiExplorer();
builder.Services.AddOpenApi();

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var dbContext = scope.ServiceProvider.GetRequiredService<AppDbContext>();
    await dbContext.Database.MigrateAsync();

    var accounts = scope.ServiceProvider.GetRequiredService<AccountService>();
    await accounts.EnsureAdministratorAsync(app.Configuration, CancellationToken.None);
}

// Configure the HTTP request pipeline.
app.UseExceptionHandler();

if (!app.Environment.IsDevelopment())
{
    // The default HSTS value is 30 days. You may want to change this for production scenarios, see https://aka.ms/aspnetcore-hsts.
    app.UseHsts();
}
else
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.UseRouting();

app.UseAuthentication();
app.UseAuthorization();

app.MapStaticAssets().AllowAnonymous();
app.MapRazorPages()
   .WithStaticAssets();

app.MapPersonEndpoints();
app.MapCameraEndpoints();
app.MapIdentificationEndpoints();
app.MapLiveEndpoints();
app.MapInternalEndpoints();
app.MapAccessEndpoints();

app.Run();
