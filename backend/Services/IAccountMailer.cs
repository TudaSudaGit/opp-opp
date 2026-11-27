using bugtracker.Entities;

namespace bugtracker.Services;

public interface IAccountMailer
{
    Task SendConfirmationAsync(User user, string token, CancellationToken cancellationToken);

    Task SendPasswordResetAsync(User user, string token, CancellationToken cancellationToken);
}