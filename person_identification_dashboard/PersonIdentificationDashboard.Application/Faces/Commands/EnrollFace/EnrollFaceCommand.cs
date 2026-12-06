using MediatR;

namespace PersonIdentificationDashboard.Application.Faces.Commands.EnrollFace;

public sealed record EnrollFaceCommand(Guid PersonId, Stream ImageStream) : IRequest<Guid>;
