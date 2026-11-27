using bugtracker.Dtos;
using bugtracker.Enums;

namespace bugtracker.Services;

public interface ITicketService
{
    Task<IReadOnlyList<TicketListItemDto>> GetListAsync(
        int? softwareId,
        TicketStatus? status,
        int? assigneeId,
        CancellationToken cancellationToken);

    Task<TicketDetailsDto?> GetByIdAsync(int id, CancellationToken cancellationToken);

    Task<TicketResult> CreateAsync(
        int actorId,
        CreateTicketRequest request,
        CancellationToken cancellationToken);

    Task<TicketResult> AssignAsync(
        int id,
        int actorId,
        AssignTicketRequest request,
        CancellationToken cancellationToken);

    Task<TicketResult> ChangePriorityAsync(
        int id,
        ChangePriorityRequest request,
        CancellationToken cancellationToken);

    Task<TicketResult> TakeAsync(int id, int actorId, CancellationToken cancellationToken);

    Task<TicketResult> SubmitForReviewAsync(
        int id,
        int actorId,
        SubmitForReviewRequest request,
        CancellationToken cancellationToken);

    Task<TicketResult> ReturnToDevelopmentAsync(
        int id,
        int actorId,
        ReturnToDevelopmentRequest request,
        CancellationToken cancellationToken);

    Task<TicketResult> MarkMergeRequiredAsync(int id, int actorId, CancellationToken cancellationToken);

    Task<TicketResult> CloseAsync(
        int id,
        int actorId,
        CloseTicketRequest request,
        CancellationToken cancellationToken);
}