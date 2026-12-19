using MediatR;
using PersonIdentificationSystem.Contracts.Vision;

namespace PersonIdentificationSystem.Application.Identification.Commands.RecordSighting;

public sealed record RecordSightingCommand(SightingRecorded Sighting) : IRequest;
