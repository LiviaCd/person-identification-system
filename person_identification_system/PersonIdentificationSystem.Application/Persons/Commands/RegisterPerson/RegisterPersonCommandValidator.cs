using FluentValidation;

namespace PersonIdentificationSystem.Application.Persons.Commands.RegisterPerson;

public sealed class RegisterPersonCommandValidator : AbstractValidator<RegisterPersonCommand>
{
    public RegisterPersonCommandValidator()
    {
        RuleFor(c => c.FullName)
            .NotEmpty()
            .MaximumLength(200);

        RuleFor(c => c.ExternalReference)
            .MaximumLength(100);

        RuleFor(c => c.DateOfBirth)
            .InclusiveBetween(new DateOnly(1900, 1, 1), DateOnly.FromDateTime(DateTime.Today))
            .WithMessage("The date of birth must be between 1900 and today.");

        RuleFor(c => c.Gender)
            .IsInEnum();
    }
}
