using PersonIdentificationSystem.Domain.Access;
using PersonIdentificationSystem.Domain.Patterns.Behavioral.ChainOfResponsibility.Access.Handlers;

namespace PersonIdentificationSystem.Domain.Patterns.Behavioral.ChainOfResponsibility.Access;

/// <summary>The access rules in their order: the first one that refuses gives the reason.</summary>
public static class AccessPipeline
{
    private static readonly AccessHandlerDelegate Chain = Build(
        new KnownPersonHandler(),
        new ConfidenceHandler(),
        new ZoneGrantHandler(),
        new ScheduleHandler(),
        new ValidityHandler());

    public static AccessDenialReason? Refusal(AccessContext context)
    {
        Chain(context);
        return context.Refusal;
    }

    private static AccessHandlerDelegate Build(params IAccessHandler[] handlers)
    {
        AccessHandlerDelegate chain = _ => { };
        foreach (var handler in handlers.Reverse())
        {
            var next = chain;
            chain = context => handler.Handle(context, next);
        }

        return chain;
    }
}
