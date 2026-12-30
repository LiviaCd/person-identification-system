using FluentValidation;

namespace PersonIdentificationSystem.Application.Identification.Queries.GetPersonTrace;

public sealed class GetPersonTraceQueryValidator : AbstractValidator<GetPersonTraceQuery>
{
    public GetPersonTraceQueryValidator()
    {
        RuleFor(q => q.PersonId).NotEmpty();
        RuleFor(q => q.ToUtc).GreaterThan(q => q.FromUtc);
        RuleFor(q => q.ToUtc - q.FromUtc).LessThanOrEqualTo(TimeSpan.FromDays(31));
        RuleFor(q => q.MinimumConfidence).InclusiveBetween(0, 1);
    }
}
