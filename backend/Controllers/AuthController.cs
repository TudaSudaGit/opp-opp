using bugtracker.Dtos;
using bugtracker.Security;
using bugtracker.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace bugtracker.Controllers;

[ApiController]
[Route("api/auth")]
[EnableRateLimiting("auth")]
public sealed class AuthController : ControllerBase
{
    private readonly IAuthService _authService;

    public AuthController(IAuthService authService)
    {
        _authService = authService;
    }

    [HttpPost("register")]
    [EndpointSummary("Регистрация")]
    [EndpointDescription("Создаёт заявку на роль Tester, Developer или TeamLead и для входа требуются подтверждение почты и утверждение заявки")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    public async Task<ActionResult<AuthResponse>> Register(
        [FromBody] RegisterRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _authService.RegisterAsync(request, cancellationToken);

        if (result.Outcome == AuthOutcome.EmailTaken)
        {
            return Problem(
                title: "Email уже занят",
                detail: "Пользователь с таким email уже зарегистрирован.",
                statusCode: StatusCodes.Status409Conflict);
        }

        return StatusCode(StatusCodes.Status201Created, result.Response);
    }

    [HttpPost("login")]
    [EndpointSummary("Вход")]
    [ProducesResponseType(typeof(AuthResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status403Forbidden)]
    public async Task<ActionResult<AuthResponse>> Login(
        [FromBody] LoginRequest request,
        CancellationToken cancellationToken)
    {
        var result = await _authService.LoginAsync(request, cancellationToken);

        if (result.Outcome == AuthOutcome.InvalidCredentials)
        {
            return Problem(
                title: "Неверный email или пароль",
                statusCode: StatusCodes.Status401Unauthorized);
        }

        if (result.Outcome == AuthOutcome.EmailNotConfirmed)
        {
            return Problem(
                title: "Email не подтверждён",
                detail: "Подтвердите email по ссылке из письма.",
                statusCode: StatusCodes.Status403Forbidden);
        }

        if (result.Outcome == AuthOutcome.ApprovalPending)
        {
            return Problem(
                title: "Заявка ожидает утверждения",
                detail: "Почта подтверждена. Войти можно будет после утверждения заявки.",
                statusCode: StatusCodes.Status403Forbidden);
        }

        if (result.Outcome == AuthOutcome.ApprovalRejected)
        {
            return Problem(
                title: "Заявка отклонена",
                detail: "По вашей заявке принято решение об отказе.",
                statusCode: StatusCodes.Status403Forbidden);
        }

        return Ok(result.Response);
    }

    [HttpPost("confirm-email")]
    [EndpointSummary("Подтвердить email по токену из письма")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ConfirmEmail(
        [FromBody] ConfirmEmailRequest request,
        CancellationToken cancellationToken)
    {
        var confirmed = await _authService.ConfirmEmailAsync(request.Token, cancellationToken);

        if (!confirmed)
        {
            return Problem(
                title: "Ссылка недействительна",
                detail: "Ссылка устарела или уже использована.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        return NoContent();
    }

    [HttpPost("resend-confirmation")]
    [EndpointSummary("Отправить письмо подтверждения повторно")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ResendConfirmation(
        [FromBody] EmailRequest request,
        CancellationToken cancellationToken)
    {
        await _authService.ResendConfirmationAsync(request.Email, cancellationToken);

        return NoContent();
    }

    [HttpPost("forgot-password")]
    [EndpointSummary("Запросить письмо для сброса пароля")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ForgotPassword(
        [FromBody] EmailRequest request,
        CancellationToken cancellationToken)
    {
        await _authService.ForgotPasswordAsync(request.Email, cancellationToken);

        return NoContent();
    }

    [HttpPost("reset-password")]
    [EndpointSummary("Задать новый пароль по токену из письма")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> ResetPassword(
        [FromBody] ResetPasswordRequest request,
        CancellationToken cancellationToken)
    {
        var reset = await _authService.ResetPasswordAsync(request.Token, request.NewPassword, cancellationToken);

        if (!reset)
        {
            return Problem(
                title: "Ссылка недействительна",
                detail: "Ссылка устарела или уже использована.",
                statusCode: StatusCodes.Status400BadRequest);
        }

        return NoContent();
    }

    [HttpPost("change-password")]
    [Authorize]
    [EndpointSummary("Сменить пароль (нужен вход)")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ChangePassword(
        [FromBody] ChangePasswordRequest request,
        CancellationToken cancellationToken)
    {
        var changed = await _authService.ChangePasswordAsync(
            User.GetUserId(),
            request.CurrentPassword,
            request.NewPassword,
            cancellationToken);

        if (!changed)
        {
            return Problem(
                title: "Неверный текущий пароль",
                statusCode: StatusCodes.Status400BadRequest);
        }

        return NoContent();
    }
}