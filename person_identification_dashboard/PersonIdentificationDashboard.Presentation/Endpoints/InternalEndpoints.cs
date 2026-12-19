using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using PersonIdentificationDashboard.Contracts.Vision;
using PersonIdentificationDashboard.Domain.Persons;
using PersonIdentificationDashboard.Infrastructure.Video;

namespace PersonIdentificationDashboard.Presentation.Endpoints;

/// <summary>For the Vision service only: it signs in with the shared key, not with an account.</summary>
public static class InternalEndpoints
{
    public static void MapInternalEndpoints(this IEndpointRouteBuilder app) =>
        app.MapGet("/internal/persons/{id:guid}/name", async (
            Guid id,
            HttpContext context,
            IOptions<VisionOptions> options,
            IPersonRepository persons,
            CancellationToken cancellationToken) =>
        {
            var given = Encoding.UTF8.GetBytes(context.Request.Headers[DashboardApi.ApiKeyHeader].ToString());
            if (string.IsNullOrWhiteSpace(options.Value.ApiKey)
                || !CryptographicOperations.FixedTimeEquals(given, Encoding.UTF8.GetBytes(options.Value.ApiKey)))
            {
                return Results.Unauthorized();
            }

            var person = await persons.GetByIdAsync(id, cancellationToken);
            return person is null ? Results.NotFound() : Results.Ok(new PersonName(person.FullName));
        }).AllowAnonymous();
}
