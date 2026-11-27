namespace bugtracker.Services;

public sealed class LogEmailService : IEmailService
{
    private readonly ILogger<LogEmailService> _logger;

    public LogEmailService(ILogger<LogEmailService> logger)
    {
        _logger = logger;
    }

    public Task SendAsync(
        string toAddress,
        string subject,
        string htmlBody,
        CancellationToken cancellationToken)
    {
        _logger.LogWarning("Письмо не отправлено (режим Log). Кому: {To}. Тема: {Subject}. Текст: {Body}", toAddress, subject, htmlBody);

        return Task.CompletedTask;
    }
}