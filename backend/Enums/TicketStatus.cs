using System.Text.Json.Serialization;

namespace bugtracker.Enums;

[JsonConverter(typeof(JsonStringEnumConverter))]
public enum TicketStatus
{
    Unassigned,
    Assigned,
    InProgress,
    Review,
    AwaitingMerge,
    Closed
}