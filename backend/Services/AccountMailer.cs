using System.Net;
using bugtracker.Entities;
using bugtracker.Settings;
using Microsoft.Extensions.Options;

namespace bugtracker.Services;

public sealed class AccountMailer : IAccountMailer
{
    private readonly IEmailService _emailService;
    private readonly string _baseUrl;

    public AccountMailer(IEmailService emailService, IOptions<EmailOptions> options)
    {
        _emailService = emailService;
        _baseUrl = options.Value.FrontendBaseUrl.TrimEnd('/');
    }

    public async Task SendConfirmationAsync(User user, string token, CancellationToken cancellationToken)
    {
        var link = $"{_baseUrl}/loginregister.html?action=reset-password&token={Uri.EscapeDataString(token)}";

        var body = $"""
            <p>Здравствуйте, {WebUtility.HtmlEncode(user.Name)}!</p>
            <p>Чтобы подтвердить email в BugTracker, перейдите по ссылке:</p>
            <p><a href="{link}">{link}</a></p>
            <p>Ссылка действует 24 часа. Если вы не регистрировались, просто проигнорируйте письмо.</p>
            """;

        await _emailService.SendAsync(user.Email, "Подтверждение email — BugTracker", body, cancellationToken);
    }

    public async Task SendPasswordResetAsync(User user, string token, CancellationToken cancellationToken)
    {
        var link = $"{_baseUrl}/reset-password?token={Uri.EscapeDataString(token)}";

        var body = $"""
            <p>Здравствуйте, {WebUtility.HtmlEncode(user.Name)}!</p>
            <p>Чтобы задать новый пароль, перейдите по ссылке:</p>
            <p><a href="{link}">{link}</a></p>
            <p>Ссылка действует 30 минут. Если вы не запрашивали сброс, проигнорируйте письмо.</p>
            """;

        await _emailService.SendAsync(user.Email, "Восстановление пароля — BugTracker", body, cancellationToken);
    }
}