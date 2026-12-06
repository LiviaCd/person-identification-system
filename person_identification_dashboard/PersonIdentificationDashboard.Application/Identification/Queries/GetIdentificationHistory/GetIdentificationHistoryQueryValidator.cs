using FluentValidation;

namespace PersonIdentificationDashboard.Application.Identification.Queries.GetIdentificationHistory;

public sealed class GetIdentificationHistoryQueryValidator : AbstractValidator<GetIdentificationHistoryQuery>
{
    public GetIdentificationHistoryQueryValidator()
    {
        RuleFor(q => q.Page).GreaterThanOrEqualTo(1);
        RuleFor(q => q.PageSize).InclusiveBetween(1, 100);
    }
}
