using FluentValidation;

namespace PersonIdentificationSystem.Application.Cameras.Commands.UpdateCamera;

public sealed class UpdateCameraCommandValidator : AbstractValidator<UpdateCameraCommand>
{
    public UpdateCameraCommandValidator()
    {
        RuleFor(c => c.CameraId).NotEmpty();
        RuleFor(c => c.Name).NotEmpty().MaximumLength(100);
        RuleFor(c => c.Direction).IsInEnum();
        RuleFor(c => c.Location).MaximumLength(200);
        RuleFor(c => c.Latitude).InclusiveBetween(-90, 90);
        RuleFor(c => c.Longitude).InclusiveBetween(-180, 180);
        RuleFor(c => c).Must(c => (c.Latitude is null) == (c.Longitude is null)).WithMessage("A position needs both a latitude and a longitude.");
        RuleFor(c => c.Kind).IsInEnum();
        RuleFor(c => c.Address).MaximumLength(500);
        RuleFor(c => c)
            .Must(c => (c.Kind is null) == string.IsNullOrWhiteSpace(c.Address))
            .WithMessage("A new source needs both a kind and an address.");
    }
}
