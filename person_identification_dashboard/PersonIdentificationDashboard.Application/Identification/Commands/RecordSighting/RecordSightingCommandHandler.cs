using MediatR;

namespace PersonIdentificationDashboard.Application.Identification.Commands.RecordSighting;

public sealed class RecordSightingCommandHandler(IdentificationWorkflow workflow) : IRequestHandler<RecordSightingCommand>
{
    public Task Handle(RecordSightingCommand request, CancellationToken cancellationToken) =>
        workflow.RecordSightingAsync(request.Sighting, cancellationToken);
}
