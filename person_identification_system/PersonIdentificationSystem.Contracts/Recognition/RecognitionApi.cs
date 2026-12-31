namespace PersonIdentificationSystem.Contracts.Recognition;

/// <summary>The HTTP routes of the Recognition service, shared by the server and its client.</summary>
public static class RecognitionApi
{
    public const string ApiKeyHeader = "X-Api-Key";
    public const string IdentifyFrame = "/api/identify/frame";
    public const string IdentifyPhoto = "/api/identify/photo";
    public const string QueryFaces = "/api/faces/query";

    public static string Person(Guid personId) => $"/api/persons/{personId}";

    public static string PersonFaces(Guid personId) => $"/api/persons/{personId}/faces";

    public static string PersonFace(Guid personId, Guid templateId) => $"/api/persons/{personId}/faces/{templateId}";
}
