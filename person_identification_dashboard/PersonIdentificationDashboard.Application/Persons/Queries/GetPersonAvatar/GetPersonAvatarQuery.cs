using MediatR;

namespace PersonIdentificationDashboard.Application.Persons.Queries.GetPersonAvatar;

/// <summary>The small face picture of a person. Null when the person is unknown or has none.</summary>
public sealed record GetPersonAvatarQuery(Guid PersonId) : IRequest<byte[]?>;
