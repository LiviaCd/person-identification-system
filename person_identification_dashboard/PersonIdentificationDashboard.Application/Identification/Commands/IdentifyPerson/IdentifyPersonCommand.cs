using MediatR;

namespace PersonIdentificationDashboard.Application.Identification.Commands.IdentifyPerson;

public sealed record IdentifyPersonCommand(Stream ImageStream) : IRequest<IdentificationResultDto>;
