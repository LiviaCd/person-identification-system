using FluentValidation;

namespace PersonIdentificationSystem.Application.Cameras.Commands.RegisterCamera;

public sealed class RegisterCameraCommandValidator : AbstractValidator<RegisterCameraCommand>
{
    public RegisterCameraCommandValidator()
    {
        RuleFor(c => c.Name).NotEmpty().MaximumLength(100);
        RuleFor(c => c.Kind).IsInEnum();
        RuleFor(c => c.Address).NotEmpty().MaximumLength(500);
        RuleFor(c => c.Direction).IsInEnum();
        RuleFor(c => c.Location).MaximumLength(200);
        RuleFor(c => c.Latitude).InclusiveBetween(-90, 90);
        RuleFor(c => c.Longitude).InclusiveBetween(-180, 180);
        RuleFor(c => c).Must(c => (c.Latitude is null) == (c.Longitude is null)).WithMessage("A position needs both a latitude and a longitude.");
    }
}
