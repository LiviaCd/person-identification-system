using PersonIdentificationSystem.Domain.Access;

namespace PersonIdentificationSystem.Domain.Patterns.Behavioral.ChainOfResponsibility.Access.Handlers;

public sealed class ValidityHandler : IAccessHandler
{
    public void Handle(AccessContext context, AccessHandlerDelegate next)
    {
        // Every grant left has a shift that holds this moment.
        var shifts = context.Grants.Select(g => (Grant: g, Date: g.ShiftDate(context.LocalTime)!.Value)).ToList();
        if (!shifts.Any(s => !(s.Date < s.Grant.ValidFrom) && !(s.Date > s.Grant.ValidUntil)))
        {
            context.Refusal = shifts.Any(s => s.Date < s.Grant.ValidFrom)
                ? AccessDenialReason.NotYetValid
                : AccessDenialReason.Expired;
            return;
        }

        next(context);
    }
}
