using System.Text.Json.Serialization;

namespace PersonIdentificationSystem.Domain.Organizations;

/// <summary>What an organization uses the system for. It has one mode, chosen when it is created.</summary>
[JsonConverter(typeof(JsonStringEnumConverter))]
public enum OrganizationMode
{
    AccessControl = 1,
    PublicSafety = 2,
}
