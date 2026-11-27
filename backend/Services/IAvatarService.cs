namespace bugtracker.Services;

public enum AvatarOutcome
{
    Success,
    UserNotFound,
    InvalidFile
}

public sealed record AvatarResult(AvatarOutcome Outcome, string? AvatarUrl = null, string? Error = null);

public sealed record AvatarFile(Stream Content, string ContentType);

public interface IAvatarService
{
    Task<AvatarResult> SetAsync(int userId, Stream content, long length, CancellationToken cancellationToken);

    Task<AvatarFile?> GetAsync(int userId, CancellationToken cancellationToken);

    Task<bool> RemoveAsync(int userId, CancellationToken cancellationToken);
}