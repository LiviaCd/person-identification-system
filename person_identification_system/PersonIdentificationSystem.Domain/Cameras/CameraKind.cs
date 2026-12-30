using System.Text.Json.Serialization;

namespace PersonIdentificationSystem.Domain.Cameras;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum CameraKind
{
    Webcam,
    Rtsp,
    HttpStream,
    VideoFile,
}
