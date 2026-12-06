using FluentValidation;

namespace PersonIdentificationDashboard.Application.Persons.Queries.ListPersons;

public sealed class ListPersonsQueryValidator : AbstractValidator<ListPersonsQuery>
{
    public ListPersonsQueryValidator()
    {
        RuleFor(q => q.Page).GreaterThanOrEqualTo(1);
        RuleFor(q => q.PageSize).InclusiveBetween(1, 100);
    }
}
