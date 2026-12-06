namespace PersonIdentificationDashboard.Domain.Exceptions;

/// <summary>Raised when a business rule enforced by the domain model is violated.</summary>
public class DomainException : Exception
{
    public DomainException(string message) : base(message)
    {
    }
}
