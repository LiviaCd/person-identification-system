using FluentValidation.Results;

namespace PersonIdentificationDashboard.Application.Common.Exceptions;

/// <summary>Raised by <see cref="Behaviors.ValidationBehavior{TRequest,TResponse}"/> when a command or query fails validation.</summary>
public sealed class ValidationException : Exception
{
    public IReadOnlyDictionary<string, string[]> Errors { get; }

    public ValidationException(IEnumerable<ValidationFailure> failures)
        : base("One or more validation failures occurred.")
    {
        Errors = failures
            .GroupBy(f => f.PropertyName)
            .ToDictionary(g => g.Key, g => g.Select(f => f.ErrorMessage).ToArray());
    }
}
