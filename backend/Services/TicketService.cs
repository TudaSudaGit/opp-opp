using System.Globalization;
using bugtracker.Data;
using bugtracker.Dtos;
using bugtracker.Entities;
using bugtracker.Enums;
using Microsoft.EntityFrameworkCore;

namespace bugtracker.Services;

public sealed class TicketService : ITicketService
{
    private readonly AppDbContext _db;

    public TicketService(AppDbContext db)
    {
        _db = db;
    }

    public async Task<IReadOnlyList<TicketListItemDto>> GetListAsync(
        int? softwareId,
        TicketStatus? status,
        int? assigneeId,
        CancellationToken cancellationToken)
    {
        var query = _db.Tickets.AsNoTracking();

        if (softwareId is not null)
        {
            query = query.Where(ticket => ticket.SoftwareId == softwareId.Value);
        }

        if (status is not null)
        {
            query = query.Where(ticket => ticket.Status == status.Value);
        }

        if (assigneeId is not null)
        {
            query = query.Where(ticket => ticket.AssigneeId == assigneeId.Value);
        }

        var tickets = await query
            .Include(ticket => ticket.Author)
            .Include(ticket => ticket.Assignee)
            .OrderByDescending(ticket => ticket.Id)
            .ToListAsync(cancellationToken);

        return tickets.Select(TicketMapper.ToListItem).ToList();
    }

    public async Task<TicketDetailsDto?> GetByIdAsync(int id, CancellationToken cancellationToken)
    {
        var ticket = await _db.Tickets
            .AsNoTracking()
            .Include(item => item.Software)
            .Include(item => item.Author)
            .Include(item => item.Assignee)
            .Include(item => item.Release)
            .Include(item => item.Comments).ThenInclude(comment => comment.Author)
            .Include(item => item.Attachments)
            .AsSplitQuery()
            .FirstOrDefaultAsync(item => item.Id == id, cancellationToken);

        return ticket is null ? null : TicketMapper.ToDetails(ticket);
    }

    public async Task<TicketResult> CreateAsync(
        int actorId,
        CreateTicketRequest request,
        CancellationToken cancellationToken)
    {
        var softwareExists = await _db.Software
            .AnyAsync(software => software.Id == request.SoftwareId, cancellationToken);

        if (!softwareExists)
        {
            return TicketResult.Invalid(nameof(request.SoftwareId), "ПО не найдено.");
        }

        var ticket = new Ticket
        {
            Title = request.Title.Trim(),
            Description = request.Description.Trim(),
            StepsToReproduce = request.StepsToReproduce.Trim(),
            Status = TicketStatus.Unassigned,
            Priority = request.Priority,
            SoftwareId = request.SoftwareId,
            AuthorId = actorId
        };

        var teamLeadIds = await _db.Users
            .Where(user => user.Role == Role.TeamLead
                && user.EmailConfirmed
                && user.ApprovalStatus == ApprovalStatus.Approved)
            .Select(user => user.Id)
            .ToListAsync(cancellationToken);
        _db.Tickets.Add(ticket);
        foreach (var teamLeadId in teamLeadIds)
        {
            _db.Notifications.Add(new Notification
            {
                UserId = teamLeadId,
                Ticket = ticket,
                Text = $"Создан новый тикет «{ticket.Title}» без исполнителя.",
                CreatedAt = DateTime.UtcNow
            });
        }
        await _db.SaveChangesAsync(cancellationToken);
        return await SuccessAsync(ticket.Id, cancellationToken);
    }
    public async Task<TicketResult> AssignAsync(
        int id,
        int actorId,
        AssignTicketRequest request,
        CancellationToken cancellationToken)
    {
        var deadline = ToUtc(request.Deadline);

        if (deadline <= DateTime.UtcNow)
        {
            return TicketResult.Invalid(
                nameof(request.Deadline),
                "Введённая дата не корректна: дедлайн должен быть в будущем.");
        }

        var ticket = await FindForUpdateAsync(id, cancellationToken);

        if (ticket is null)
        {
            return TicketResult.NotFound();
        }

        if (ticket.Status != TicketStatus.Unassigned)
        {
            return StatusConflict(ticket, "назначить");
        }

        var assignee = await _db.Users
            .FirstOrDefaultAsync(user => user.Id == request.AssigneeId, cancellationToken);

        if (assignee is null)
        {
            return TicketResult.Invalid(nameof(request.AssigneeId), "Пользователь не найден.");
        }

        if (!assignee.EmailConfirmed
            || assignee.ApprovalStatus != ApprovalStatus.Approved
            || assignee.Role is not (Role.Developer or Role.TeamLead))
        {
            return TicketResult.Invalid(
                nameof(request.AssigneeId),
                "Ответственным может быть утверждённый разработчик или тимлид.");
        }

        ticket.Status = TicketStatus.Assigned;
        ticket.AssigneeId = assignee.Id;
        ticket.Deadline = deadline;

        if (request.Priority is { } priority)
        {
            ticket.Priority = priority;
        }

        AddComment(
            ticket.Id,
            actorId,
            $"Обоснование дедлайна: {request.Justification.Trim()}");

        var deadlineText = deadline.ToString("dd.MM.yyyy HH:mm", CultureInfo.InvariantCulture);

        AddNotification(
            assignee.Id,
            ticket.Id,
            $"Вам назначен тикет #{ticket.Id} «{ticket.Title}». Дедлайн: {deadlineText} UTC");

        await _db.SaveChangesAsync(cancellationToken);

        return await SuccessAsync(ticket.Id, cancellationToken);
    }

    public async Task<TicketResult> ChangePriorityAsync(
        int id,
        ChangePriorityRequest request,
        CancellationToken cancellationToken)
    {
        var ticket = await FindForUpdateAsync(id, cancellationToken);

        if (ticket is null)
        {
            return TicketResult.NotFound();
        }

        if (ticket.Status == TicketStatus.Closed)
        {
            return StatusConflict(ticket, "изменить приоритет");
        }

        ticket.Priority = request.Priority;
        await _db.SaveChangesAsync(cancellationToken);

        return await SuccessAsync(ticket.Id, cancellationToken);
    }

    public async Task<TicketResult> TakeAsync(int id, int actorId, CancellationToken cancellationToken)
    {
        var ticket = await FindForUpdateAsync(id, cancellationToken);

        if (ticket is null)
        {
            return TicketResult.NotFound();
        }

        if (ticket.Status is not (TicketStatus.Assigned or TicketStatus.AwaitingMerge))
        {
            return StatusConflict(ticket, "взять в работу");
        }

        if (ticket.AssigneeId != actorId)
        {
            return NotAssignee();
        }

        ticket.Status = TicketStatus.InProgress;
        await _db.SaveChangesAsync(cancellationToken);

        return await SuccessAsync(ticket.Id, cancellationToken);
    }

    public async Task<TicketResult> SubmitForReviewAsync(
        int id,
        int actorId,
        SubmitForReviewRequest request,
        CancellationToken cancellationToken)
    {
        var ticket = await FindForUpdateAsync(id, cancellationToken);

        if (ticket is null)
        {
            return TicketResult.NotFound();
        }

        if (ticket.Status != TicketStatus.InProgress)
        {
            return StatusConflict(ticket, "отправить на проверку");
        }

        if (ticket.AssigneeId != actorId)
        {
            return NotAssignee();
        }

        ticket.Status = TicketStatus.Review;
        ticket.CommitOrMergeRequestUrl = request.CommitOrMergeRequestUrl.Trim();

        if (!string.IsNullOrWhiteSpace(request.Comment))
        {
            AddComment(ticket.Id, actorId, $"Комментарий при отправке на проверку: {request.Comment.Trim()}");
        }

        var testerIds = await _db.Users
            .Where(user => user.Role == Role.Tester
                && user.EmailConfirmed
                && user.ApprovalStatus == ApprovalStatus.Approved)
            .Select(user => user.Id)
            .ToListAsync(cancellationToken);

        foreach (var testerId in testerIds)
        {
            AddNotification(
                testerId,
                ticket.Id,
                $"Тикет #{ticket.Id} «{ticket.Title}» отправлен на проверку.");
        }

        await _db.SaveChangesAsync(cancellationToken);

        return await SuccessAsync(ticket.Id, cancellationToken);
    }

    public async Task<TicketResult> ReturnToDevelopmentAsync(
        int id,
        int actorId,
        ReturnToDevelopmentRequest request,
        CancellationToken cancellationToken)
    {
        var ticket = await FindForUpdateAsync(id, cancellationToken);

        if (ticket is null)
        {
            return TicketResult.NotFound();
        }

        if (ticket.Status != TicketStatus.Review)
        {
            return StatusConflict(ticket, "вернуть на доработку");
        }

        ticket.Status = TicketStatus.Assigned;

        AddComment(ticket.Id, actorId, $"Причина возврата: {request.Reason.Trim()}");
        NotifyAssignee(ticket, actorId, $"Тикет #{ticket.Id} «{ticket.Title}» возвращён на доработку.");

        await _db.SaveChangesAsync(cancellationToken);

        return await SuccessAsync(ticket.Id, cancellationToken);
    }

    public async Task<TicketResult> MarkMergeRequiredAsync(
        int id,
        int actorId,
        CancellationToken cancellationToken)
    {
        var ticket = await FindForUpdateAsync(id, cancellationToken);

        if (ticket is null)
        {
            return TicketResult.NotFound();
        }

        if (ticket.Status != TicketStatus.Review)
        {
            return StatusConflict(ticket, "сообщить о необходимости слияния");
        }

        ticket.Status = TicketStatus.AwaitingMerge;

        NotifyAssignee(ticket, actorId, $"Тикет #{ticket.Id} «{ticket.Title}» требует слияния.");

        await _db.SaveChangesAsync(cancellationToken);

        return await SuccessAsync(ticket.Id, cancellationToken);
    }

    public async Task<TicketResult> CloseAsync(
        int id,
        int actorId,
        CloseTicketRequest request,
        CancellationToken cancellationToken)
    {
        var ticket = await FindForUpdateAsync(id, cancellationToken);

        if (ticket is null)
        {
            return TicketResult.NotFound();
        }

        if (ticket.Status != TicketStatus.Review)
        {
            return StatusConflict(ticket, "закрыть");
        }

        var version = request.ReleaseVersion.Trim();

        await using var transaction =
            await _db.Database.BeginTransactionAsync(cancellationToken);

        await _db.Database.ExecuteSqlInterpolatedAsync(
            $"""
            INSERT INTO "Releases" ("SoftwareId", "Version")
            VALUES ({ticket.SoftwareId}, {version})
            ON CONFLICT ("SoftwareId", "Version") DO NOTHING
            """,
            cancellationToken);

        ticket.Release = await _db.Releases.SingleAsync(
            release => release.SoftwareId == ticket.SoftwareId
                && release.Version == version,
            cancellationToken);

        ticket.Status = TicketStatus.Closed;

        await _db.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return await SuccessAsync(ticket.Id, cancellationToken);
    }

    private Task<Ticket?> FindForUpdateAsync(int id, CancellationToken cancellationToken) =>
        _db.Tickets.FirstOrDefaultAsync(ticket => ticket.Id == id, cancellationToken);

    private async Task<TicketResult> SuccessAsync(int id, CancellationToken cancellationToken)
    {
        var details = await GetByIdAsync(id, cancellationToken);

        return details is null ? TicketResult.NotFound() : TicketResult.Success(details);
    }

    private void AddComment(int ticketId, int authorId, string text)
    {
        _db.Comments.Add(new Comment
        {
            TicketId = ticketId,
            AuthorId = authorId,
            Text = text,
            CreatedAt = DateTime.UtcNow
        });
    }

    private void AddNotification(int userId, int ticketId, string text)
    {
        _db.Notifications.Add(new Notification
        {
            UserId = userId,
            TicketId = ticketId,
            Text = text,
            CreatedAt = DateTime.UtcNow
        });
    }

    private void NotifyAssignee(Ticket ticket, int actorId, string text)
    {
        if (ticket.AssigneeId is int assigneeId && assigneeId != actorId)
        {
            AddNotification(assigneeId, ticket.Id, text);
        }
    }

    private static TicketResult StatusConflict(Ticket ticket, string action) =>
        TicketResult.Conflict($"Нельзя выполнить действие «{action}» для тикета в статусе {ticket.Status}.");

    private static TicketResult NotAssignee() =>
        TicketResult.Forbidden("Это действие доступно только ответственному, на которого назначен тикет.");

    private static DateTime ToUtc(DateTime value) => value.Kind switch
    {
        DateTimeKind.Utc => value,
        DateTimeKind.Local => value.ToUniversalTime(),
        _ => DateTime.SpecifyKind(value, DateTimeKind.Utc)
    };
}