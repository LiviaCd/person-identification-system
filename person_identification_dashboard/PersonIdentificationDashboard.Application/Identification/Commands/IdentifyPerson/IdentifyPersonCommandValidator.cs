using FluentValidation;

namespace PersonIdentificationDashboard.Application.Identification.Commands.IdentifyPerson;

public sealed class IdentifyPersonCommandValidator : AbstractValidator<IdentifyPersonCommand>
{
    public IdentifyPersonCommandValidator()
    {
        RuleFor(c => c.ImageStream).NotNull();
    }
}
