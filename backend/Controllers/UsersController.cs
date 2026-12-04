using bugtracker.Dtos;
using bugtracker.Security;
using bugtracker.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace bugtracker.Controllers;

[ApiController]
[Authorize]
[Route("api/users")]
public sealed class UsersController : ControllerBase
{
    private readonly IUserService _userService;

    public UsersController(IUserService userService)
    {
        _userService = userService;
    }

    [HttpGet]
    [Authorize(Roles = RoleNames.ProjectMembers)]
    [EndpointSummary("Список пользователей")]
    [ProducesResponseType(typeof(List<UserDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<ActionResult<List<UserDto>>> GetAll(CancellationToken cancellationToken)
    {
        var users = await _userService.GetAllAsync(cancellationToken);

        return Ok(users);
    }

    [HttpGet("{userId:int}/notifications")]
    [Authorize(Roles = RoleNames.ProjectMembers)]
    [EndpointSummary("Уведомления пользователя (только свои)")]
    [ProducesResponseType(typeof(List<NotificationDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<List<NotificationDto>>> GetNotifications(
        int userId,
        CancellationToken cancellationToken)
    {
        if (userId != User.GetUserId())
        {
            return Problem(
                title: "Доступ запрещён",
                detail: "Можно читать только свои уведомления.",
                statusCode: StatusCodes.Status403Forbidden);
        }

        var notifications = await _userService.GetNotificationsAsync(userId, cancellationToken);

        if (notifications is null)
        {
            return NotFound();
        }

        return Ok(notifications);
    }

    [HttpGet("me")]
    [EndpointSummary("Профиль текущего пользователя")]
    [ProducesResponseType(typeof(ProfileDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ProfileDto>> GetMe(CancellationToken cancellationToken)
    {
        var profile = await _userService.GetProfileAsync(User.GetUserId(), cancellationToken);

        if (profile is null)
        {
            return NotFound();
        }

        return Ok(profile);
    }
}
