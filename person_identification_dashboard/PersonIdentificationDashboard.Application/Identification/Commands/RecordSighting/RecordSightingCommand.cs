using MediatR;
using PersonIdentificationDashboard.Contracts.Vision;

namespace PersonIdentificationDashboard.Application.Identification.Commands.RecordSighting;

public sealed record RecordSightingCommand(SightingRecorded Sighting) : IRequest;
