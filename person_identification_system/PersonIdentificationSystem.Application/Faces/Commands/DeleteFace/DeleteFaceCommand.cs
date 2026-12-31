using MediatR;

namespace PersonIdentificationSystem.Application.Faces.Commands.DeleteFace;

/// <summary>Deletes the person's photo and everything they can be recognized by.</summary>
public sealed record DeleteFaceCommand(Guid PersonId) : IRequest;
