using System.Text.Json.Serialization;

namespace PersonIdentificationSystem.Domain.Persons;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum Gender
{
    Female = 1,
    Male = 2
}
