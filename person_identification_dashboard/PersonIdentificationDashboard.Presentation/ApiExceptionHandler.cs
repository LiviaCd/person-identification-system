using Microsoft.AspNetCore.Diagnostics;
using PersonIdentificationDashboard.Application.Common.Exceptions;
using PersonIdentificationDashboard.Contracts.Recognition;
using PersonIdentificationDashboard.Domain.Exceptions;
using PersonIdentificationDashboard.Infrastructure.Video;

namespace PersonIdentificationDashboard.Presentation;

/// <summary>Maps exceptions raised by the Application/Domain/Infrastructure layers to HTTP problem responses.</summary>
public sealed class ApiExceptionHandler(ILogger<ApiExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        var (statusCode, title) = exception switch
        {
            ValidationException => (StatusCodes.Status400BadRequest, "One or more validation errors occurred."),
            PersonNotFoundException => (StatusCodes.Status404NotFound, exception.Message),
            FaceNotDetectedException => (StatusCodes.Status422UnprocessableEntity, exception.Message),
            VideoSourceNotAvailableException => (StatusCodes.Status400BadRequest, exception.Message),
            DomainException => (StatusCodes.Status400BadRequest, exception.Message),
            RecognitionUnavailableException => (StatusCodes.Status503ServiceUnavailable, exception.Message),
            _ => (StatusCodes.Status500InternalServerError, "An unexpected error occurred."),
        };

        if (statusCode == StatusCodes.Status500InternalServerError)
        {
            logger.LogError(exception, "Unhandled exception while processing {Path}", httpContext.Request.Path);
        }

        httpContext.Response.StatusCode = statusCode;

        var problemDetails = new Microsoft.AspNetCore.Mvc.ProblemDetails
        {
            Status = statusCode,
            Title = title,
        };

        if (exception is ValidationException validationException)
        {
            problemDetails.Extensions["errors"] = validationException.Errors;
        }

        await httpContext.Response.WriteAsJsonAsync(problemDetails, cancellationToken);

        return true;
    }
}
