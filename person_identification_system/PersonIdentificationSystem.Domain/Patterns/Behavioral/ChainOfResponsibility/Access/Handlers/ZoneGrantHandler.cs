using PersonIdentificationSystem.Domain.Access;

namespace PersonIdentificationSystem.Domain.Patterns.Behavioral.ChainOfResponsibility.Access.Handlers;

public sealed class ZoneGrantHandler : IAccessHandler
{
    public void Handle(AccessContext context, AccessHandlerDelegate next)
    {
        context.Grants = context.Grants.Where(g => context.ZoneIds.Contains(g.ZoneId)).ToList();
        if (context.Grants.Count == 0)
        {
            context.Refusal = AccessDenialReason.NoAccessToZone;
            return;
        }

        next(context);
    }
}
