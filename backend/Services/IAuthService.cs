using bugtracker.Dtos;

namespace bugtracker.Services;

public enum AuthOutcome
{
    Success,
    EmailTaken,
    InvalidCredentials,
    EmailNotConfirmed,
    ApprovalPending,
    ApprovalRejected
}

public sealed record AuthResult(AuthOutcome Outcome, AuthResponse? Response = null);

public interface IAuthService
{
    Task<AuthResult> RegisterAsync(RegisterRequest request, CancellationToken cancellationToken);

    Task<AuthResult> LoginAsync(LoginRequest request, CancellationToken cancellationToken);

    Task<bool> ConfirmEmailAsync(string token, CancellationToken cancellationToken);

    Task ResendConfirmationAsync(string email, CancellationToken cancellationToken);

    Task ForgotPasswordAsync(string email, CancellationToken cancellationToken);

    Task<bool> ResetPasswordAsync(string token, string newPassword, CancellationToken cancellationToken);

    Task<bool> ChangePasswordAsync(
        int userId,
        string currentPassword,
        string newPassword,
        CancellationToken cancellationToken);
}