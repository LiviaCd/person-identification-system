using MediatR;

namespace PersonIdentificationSystem.Application.Faces.Commands.EnrollFace;

public sealed record EnrollFaceCommand(Guid PersonId, Stream ImageStream) : IRequest<Guid>;
