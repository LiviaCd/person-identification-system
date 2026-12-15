using FluentValidation;

namespace PersonIdentificationDashboard.Application.Identification.Queries.GetIdentificationActivity;

public sealed class GetIdentificationActivityQueryValidator : AbstractValidator<GetIdentificationActivityQuery>
{
    public GetIdentificationActivityQueryValidator()
    {
        RuleFor(q => q.Days).InclusiveBetween(1, 90);
        RuleFor(q => q.TimeZone).NotNull();
    }
}
