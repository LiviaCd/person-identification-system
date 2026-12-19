using MediatR;
using PersonIdentificationDashboard.Application.Common.Interfaces;

namespace PersonIdentificationDashboard.Application.Identification.Commands.IdentifyTrack;

/// <summary>
/// Identifies one tracked face, found in <paramref name="Frame"/>; the track may move on while this
/// runs. Run one at a time per session, because <paramref name="Throttle"/> is not thread-safe.
/// </summary>
public sealed record IdentifyTrackCommand(
    RawImageFrame Frame,
    FaceTracker.IdentificationRequest Request,
    FaceTracker Tracker,
    AttemptLogThrottle Throttle,
    string? Camera = null) : IRequest;
