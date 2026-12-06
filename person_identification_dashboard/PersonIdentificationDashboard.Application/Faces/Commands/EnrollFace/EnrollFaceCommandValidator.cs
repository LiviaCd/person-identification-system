using FluentValidation;

namespace PersonIdentificationDashboard.Application.Faces.Commands.EnrollFace;

public sealed class EnrollFaceCommandValidator : AbstractValidator<EnrollFaceCommand>
{
    public EnrollFaceCommandValidator()
    {
        RuleFor(c => c.PersonId).NotEmpty();
        RuleFor(c => c.ImageStream).NotNull();
    }
}
