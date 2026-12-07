using MediatR;
using PersonIdentificationDashboard.Application.Common.Interfaces;

namespace PersonIdentificationDashboard.Application.Identification.Commands.TrackFaces;

/// <summary>
/// Locates every face in a video frame and updates the session's tracks. Cheap enough to run
/// continuously: identification is left to <see cref="IdentifyTrack.IdentifyTrackCommand"/>.
/// </summary>
public sealed record TrackFacesCommand(RawImageFrame Frame, FaceTracker Tracker, DateTimeOffset CapturedAtUtc) : IRequest;
