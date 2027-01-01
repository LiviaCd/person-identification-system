using PersonIdentificationSystem.Domain.Access;

namespace PersonIdentificationSystem.Domain.Patterns.Behavioral.ChainOfResponsibility.Access.Handlers;

public sealed class KnownPersonHandler : IAccessHandler
{
    public void Handle(AccessContext context, AccessHandlerDelegate next)
    {
        if (context.PersonId is null)
        {
            context.Refusal = context.FaceHidden ? AccessDenialReason.FaceNotVisible : AccessDenialReason.UnknownPerson;
            return;
        }

        next(context);
    }
}
