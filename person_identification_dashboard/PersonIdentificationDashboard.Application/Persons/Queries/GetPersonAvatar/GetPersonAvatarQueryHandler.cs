using MediatR;
using PersonIdentificationDashboard.Domain.Persons;

namespace PersonIdentificationDashboard.Application.Persons.Queries.GetPersonAvatar;

public sealed class GetPersonAvatarQueryHandler(IPersonRepository personRepository)
    : IRequestHandler<GetPersonAvatarQuery, byte[]?>
{
    public async Task<byte[]?> Handle(GetPersonAvatarQuery request, CancellationToken cancellationToken)
    {
        var person = await personRepository.GetByIdAsync(request.PersonId, cancellationToken);
        return person?.Avatar is { Length: > 0 } avatar ? avatar : null;
    }
}
