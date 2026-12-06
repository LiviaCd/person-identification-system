using FluentValidation;

namespace PersonIdentificationDashboard.Application.Persons.Commands.RegisterPerson;

public sealed class RegisterPersonCommandValidator : AbstractValidator<RegisterPersonCommand>
{
    public RegisterPersonCommandValidator()
    {
        RuleFor(c => c.FullName)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(c => c.ExternalReference)
            .MaximumLength(100);
    }
}
