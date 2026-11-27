using bugtracker.Entities;
using bugtracker.Enums;

namespace bugtracker.Services;

public interface IEmailTokenService
{
    Task<string> IssueAsync(
        int userId,
        EmailTokenPurpose purpose,
        TimeSpan lifetime,
        CancellationToken cancellationToken);

    Task<EmailToken?> FindValidAsync(
        string rawToken,
        EmailTokenPurpose purpose,
        CancellationToken cancellationToken);
}