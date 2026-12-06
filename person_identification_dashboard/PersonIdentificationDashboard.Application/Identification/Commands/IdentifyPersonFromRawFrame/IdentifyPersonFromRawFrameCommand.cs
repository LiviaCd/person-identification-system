using MediatR;
using PersonIdentificationDashboard.Application.Common.Interfaces;

namespace PersonIdentificationDashboard.Application.Identification.Commands.IdentifyPersonFromRawFrame;

/// <summary>
/// Identifies a person from an already-decoded frame (e.g. a live video frame), skipping the
/// JPEG encode/decode round trip that <see cref="IdentifyPerson.IdentifyPersonCommand"/> needs
/// for HTTP photo uploads. Produces the exact same matching and audit-logging behavior.
/// </summary>
public sealed record IdentifyPersonFromRawFrameCommand(RawImageFrame Frame) : IRequest<IdentificationResultDto>;
