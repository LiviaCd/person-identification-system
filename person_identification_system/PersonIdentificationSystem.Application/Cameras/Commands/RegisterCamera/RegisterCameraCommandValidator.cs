using FluentValidation;

namespace PersonIdentificationSystem.Application.Cameras.Commands.RegisterCamera;

public sealed class RegisterCameraCommandValidator : AbstractValidator<RegisterCameraCommand>
{
    public RegisterCameraCommandValidator()
    {
        RuleFor(c => c.Name).NotEmpty().MaximumLength(100);
        RuleFor(c => c.Kind).IsInEnum();
        RuleFor(c => c.Address).NotEmpty().MaximumLength(500);
        RuleFor(c => c.Location).MaximumLength(200);
    }
}
