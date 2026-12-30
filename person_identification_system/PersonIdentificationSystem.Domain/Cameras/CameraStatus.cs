using System.Text.Json.Serialization;

namespace PersonIdentificationSystem.Domain.Cameras;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum CameraStatus
{
    Offline,
    Connecting,
    Online,
    Failed,
}
