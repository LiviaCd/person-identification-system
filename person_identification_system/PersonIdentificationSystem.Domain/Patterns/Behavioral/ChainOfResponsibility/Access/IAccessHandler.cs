namespace PersonIdentificationSystem.Domain.Patterns.Behavioral.ChainOfResponsibility.Access;

/// <summary>
/// Chain of Responsibility: one access rule. It either refuses, by setting the reason and returning, or
/// passes the context to <paramref name="next"/>.
/// </summary>
public interface IAccessHandler
{
    void Handle(AccessContext context, AccessHandlerDelegate next);
}
