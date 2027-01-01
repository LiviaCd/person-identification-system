using MediatR;

namespace PersonIdentificationSystem.Application.Access.Queries.GetAccessEventImage;

public sealed record GetAccessEventImageQuery(Guid EventId) : IRequest<byte[]?>;
