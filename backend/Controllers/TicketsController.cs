using bugtracker.Dtos;
using bugtracker.Enums;
using bugtracker.Security;
using bugtracker.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace bugtracker.Controllers;

[ApiController]
[Authorize(Roles = RoleNames.ProjectMembers)]
[Route("api/tickets")]
[Produces("application/json")]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
public sealed class TicketsController : ControllerBase
{
    private readonly ITicketService _tickets;

    public TicketsController(ITicketService tickets)
    {
        _tickets = tickets;
    }

    [HttpGet]
    [EndpointSummary("Список тикетов с фильтрами")]
    [EndpointDescription("Все параметры необязательны и комбинируются. Например, статус Review покажет тикеты для проверки тестировщиком.")]
    [ProducesResponseType<IReadOnlyList<TicketListItemDto>>(StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<TicketListItemDto>>> GetAll(
        [FromQuery] int? softwareId,
        [FromQuery] TicketStatus? status,
        [FromQuery] int? assigneeId,
        CancellationToken cancellationToken)
    {
        var tickets = await _tickets.GetListAsync(softwareId, status, assigneeId, cancellationToken);
        return Ok(tickets);
    }

    [HttpGet("{id:int}")]
    [EndpointSummary("Тикет по идентификатору")]
    [ProducesResponseType<TicketDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<TicketDetailsDto>> GetById(int id, CancellationToken cancellationToken)
    {
        var ticket = await _tickets.GetByIdAsync(id, cancellationToken);
        return ticket is null ? NotFound() : Ok(ticket);
    }

    [HttpPost]
    [Authorize(Roles = RoleNames.Tester)]
    [EndpointSummary("Создать тикет")]
    [EndpointDescription("Сценарий «Создать тикет» (тестировщик). Автор берётся из токена. Новый тикет получает статус Unassigned. Файлы загружаются отдельным запросом после создания.")]
    [ProducesResponseType<TicketDetailsDto>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<TicketDetailsDto>> Create(
        CreateTicketRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _tickets.CreateAsync(User.GetUserId(), request, cancellationToken);

        if (result.Outcome == TicketOutcome.Success && result.Ticket is not null)
        {
            return CreatedAtAction(nameof(GetById), new { id = result.Ticket.Id }, result.Ticket);
        }

        return ToActionResult(result);
    }

    [HttpPost("{id:int}/assign")]
    [Authorize(Roles = RoleNames.TeamLead)]
    [EndpointSummary("Спланировать работу: назначить ответственного и дедлайн")]
    [EndpointDescription("Тимлид. Допустимо из статуса Unassigned → Assigned. Ответственным может быть разработчик или тимлид. Обоснование сохраняется как комментарий, ответственный получает уведомление. Дедлайн передаётся в UTC.")]
    [ProducesResponseType<TicketDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TicketDetailsDto>> Assign(
        int id,
        AssignTicketRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _tickets.AssignAsync(id, User.GetUserId(), request, cancellationToken);
        return ToActionResult(result);
    }

    [HttpPut("{id:int}/priority")]
    [Authorize(Roles = RoleNames.TeamLead)]
    [EndpointSummary("Изменить приоритет")]
    [EndpointDescription("Тимлид. Допустимо для любого тикета, кроме закрытого.")]
    [ProducesResponseType<TicketDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TicketDetailsDto>> ChangePriority(
        int id,
        ChangePriorityRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _tickets.ChangePriorityAsync(id, request, cancellationToken);
        return ToActionResult(result);
    }

    [HttpPost("{id:int}/take")]
    [Authorize(Roles = RoleNames.DeveloperOrTeamLead)]
    [EndpointSummary("Взять тикет в работу")]
    [EndpointDescription("Разработчик или тимлид, на которого назначен тикет. Допустимо из статусов Assigned и AwaitingMerge → InProgress. Тело запроса не нужно.")]
    [ProducesResponseType<TicketDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TicketDetailsDto>> Take(int id, CancellationToken cancellationToken)
    {
        var result = await _tickets.TakeAsync(id, User.GetUserId(), cancellationToken);
        return ToActionResult(result);
    }

    [HttpPost("{id:int}/review")]
    [Authorize(Roles = RoleNames.DeveloperOrTeamLead)]
    [EndpointSummary("Отправить тикет на проверку")]
    [EndpointDescription("Разработчик или тимлид, на которого назначен тикет. Допустимо из статуса InProgress → Review. Все тестировщики получают уведомление.")]
    [ProducesResponseType<TicketDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TicketDetailsDto>> SubmitForReview(
        int id,
        SubmitForReviewRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _tickets.SubmitForReviewAsync(id, User.GetUserId(), request, cancellationToken);
        return ToActionResult(result);
    }

    [HttpPost("{id:int}/return")]
    [Authorize(Roles = RoleNames.Tester)]
    [EndpointSummary("Вернуть на доработку")]
    [EndpointDescription("Тестировщик. Допустимо из статуса Review → Assigned. Причина сохраняется как комментарий, ответственный получает уведомление.")]
    [ProducesResponseType<TicketDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TicketDetailsDto>> ReturnToDevelopment(
        int id,
        ReturnToDevelopmentRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _tickets.ReturnToDevelopmentAsync(id, User.GetUserId(), request, cancellationToken);
        return ToActionResult(result);
    }

    [HttpPost("{id:int}/merge-required")]
    [Authorize(Roles = RoleNames.Tester)]
    [EndpointSummary("Сообщить о необходимости слияния")]
    [EndpointDescription("Тестировщик. Допустимо из статуса Review → AwaitingMerge. Ответственный получает уведомление. Тело запроса не нужно.")]
    [ProducesResponseType<TicketDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TicketDetailsDto>> MarkMergeRequired(
        int id,
        CancellationToken cancellationToken)
    {
        var result = await _tickets.MarkMergeRequiredAsync(id, User.GetUserId(), cancellationToken);
        return ToActionResult(result);
    }

    [HttpPost("{id:int}/close")]
    [Authorize(Roles = RoleNames.Tester)]
    [EndpointSummary("Закрыть тикет")]
    [EndpointDescription("Тестировщик. Допустимо из статуса Review → Closed. Релиз с такой версией для этого ПО находится или создаётся. Уведомления не отправляются.")]
    [ProducesResponseType<TicketDetailsDto>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<TicketDetailsDto>> Close(
        int id,
        CloseTicketRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _tickets.CloseAsync(id, User.GetUserId(), request, cancellationToken);
        return ToActionResult(result);
    }

    private ActionResult ToActionResult(TicketResult result)
    {
        switch (result.Outcome)
        {
            case TicketOutcome.Success:
                return Ok(result.Ticket);

            case TicketOutcome.NotFound:
                return NotFound();

            case TicketOutcome.ValidationFailed:
                ModelState.AddModelError(result.Field ?? string.Empty, result.Message ?? "Некорректные данные.");
                return ValidationProblem(ModelState);

            case TicketOutcome.Forbidden:
                return Problem(
                    statusCode: StatusCodes.Status403Forbidden,
                    title: "Доступ запрещён",
                    detail: result.Message);

            case TicketOutcome.Conflict:
                return Problem(
                    statusCode: StatusCodes.Status409Conflict,
                    title: "Действие недоступно",
                    detail: result.Message);

            default:
                return Problem(statusCode: StatusCodes.Status500InternalServerError);
        }
    }
}