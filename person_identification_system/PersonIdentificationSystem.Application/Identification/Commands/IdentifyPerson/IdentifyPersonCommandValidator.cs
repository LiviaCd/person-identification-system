using FluentValidation;

namespace PersonIdentificationSystem.Application.Identification.Commands.IdentifyPerson;

public sealed class IdentifyPersonCommandValidator : AbstractValidator<IdentifyPersonCommand>
{
    public IdentifyPersonCommandValidator()
    {
        RuleFor(c => c.ImageStream).NotNull();
    }
}
