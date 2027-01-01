using PersonIdentificationSystem.Domain.Access;

namespace PersonIdentificationSystem.Domain.Patterns.Behavioral.ChainOfResponsibility.Access.Handlers;

public sealed class ConfidenceHandler : IAccessHandler
{
    public void Handle(AccessContext context, AccessHandlerDelegate next)
    {
        if (context.Confidence < context.MinimumConfidence)
        {
            context.Refusal = AccessDenialReason.LowConfidence;
            return;
        }

        next(context);
    }
}
