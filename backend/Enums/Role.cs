using System.Text.Json.Serialization;

namespace bugtracker.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum Role
{
    Tester,
    Developer,
    TeamLead,
    SystemAdmin
}