using PersonIdentificationSystem.Domain.Access;

namespace PersonIdentificationSystem.Domain.Patterns.Behavioral.ChainOfResponsibility.Access.Handlers;

public sealed class ScheduleHandler : IAccessHandler
{
    public void Handle(AccessContext context, AccessHandlerDelegate next)
    {
        context.Grants = context.Grants.Where(g => g.ShiftDate(context.LocalTime) is not null).ToList();
        if (context.Grants.Count == 0)
        {
            context.Refusal = AccessDenialReason.OutsideSchedule;
            return;
        }

        next(context);
    }
}
