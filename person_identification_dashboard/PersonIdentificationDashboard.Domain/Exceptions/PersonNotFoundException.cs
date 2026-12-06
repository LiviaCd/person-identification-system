namespace PersonIdentificationDashboard.Domain.Exceptions;

public sealed class PersonNotFoundException : DomainException
{
    public PersonNotFoundException(Guid personId) : base($"Person '{personId}' was not found.")
    {
    }
}
