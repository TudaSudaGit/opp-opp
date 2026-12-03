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
    private readonly IAvatarService _avatarService;

    public UsersController(IUserService userService, IAvatarService avatarService)
    {
        _userService = userService;
        _avatarService = avatarService;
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

    [HttpPut("me/avatar")]
    [Consumes("multipart/form-data")]
    [RequestSizeLimit(3_145_728)]
    [EndpointSummary("Загрузить аватар (PNG или JPEG, до 2 МБ)")]
    [ProducesResponseType(typeof(AvatarDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<AvatarDto>> UploadAvatar(
        IFormFile file,
        CancellationToken cancellationToken)
    {
        await using var stream = file.OpenReadStream();

        var result = await _avatarService.SetAsync(User.GetUserId(), stream, file.Length, cancellationToken);

        if (result.Outcome == AvatarOutcome.UserNotFound)
        {
            return NotFound();
        }

        if (result.Outcome == AvatarOutcome.InvalidFile)
        {
            return Problem(
                title: "Файл не подходит",
                detail: result.Error,
                statusCode: StatusCodes.Status400BadRequest);
        }

        return Ok(new AvatarDto(result.AvatarUrl!));
    }

    [HttpDelete("me/avatar")]
    [EndpointSummary("Удалить аватар")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteAvatar(CancellationToken cancellationToken)
    {
        var removed = await _avatarService.RemoveAsync(User.GetUserId(), cancellationToken);

        if (!removed)
        {
            return NotFound();
        }

        return NoContent();
    }

    [HttpGet("{userId:int}/avatar")]
    [AllowAnonymous]
    [EndpointSummary("Аватар пользователя (картинка)")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetAvatar(int userId, CancellationToken cancellationToken)
    {
        var avatar = await _avatarService.GetAsync(userId, cancellationToken);

        if (avatar is null)
        {
            return NotFound();
        }

        Response.Headers.CacheControl = "public, max-age=86400";
        Response.Headers.XContentTypeOptions = "nosniff";

        return File(avatar.Content, avatar.ContentType);
    }
}