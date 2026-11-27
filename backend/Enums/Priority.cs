using System.Text.Json.Serialization;

namespace bugtracker.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum Priority
{
    Low,
    Medium,
    High,
    Critical
}