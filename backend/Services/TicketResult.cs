using bugtracker.Dtos;

namespace bugtracker.Services;

public enum TicketOutcome
{
    Success,
    NotFound,
    ValidationFailed,
    Forbidden,
    Conflict
}

public sealed record TicketResult(
    TicketOutcome Outcome,
    TicketDetailsDto? Ticket = null,
    string? Message = null,
    string? Field = null)
{
    public static TicketResult Success(TicketDetailsDto ticket) =>
        new(TicketOutcome.Success, ticket);

    public static TicketResult NotFound() =>
        new(TicketOutcome.NotFound);

    public static TicketResult Invalid(string field, string message) =>
        new(TicketOutcome.ValidationFailed, null, message, field);

    public static TicketResult Forbidden(string message) =>
        new(TicketOutcome.Forbidden, null, message);

    public static TicketResult Conflict(string message) =>
        new(TicketOutcome.Conflict, null, message);
}