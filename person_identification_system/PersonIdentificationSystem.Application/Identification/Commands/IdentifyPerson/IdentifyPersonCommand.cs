using MediatR;

namespace PersonIdentificationSystem.Application.Identification.Commands.IdentifyPerson;

public sealed record IdentifyPersonCommand(Stream ImageStream) : IRequest<IdentificationResultDto>;
