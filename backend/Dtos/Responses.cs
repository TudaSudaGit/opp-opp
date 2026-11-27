using bugtracker.Enums;
using System.ComponentModel.DataAnnotations;

namespace bugtracker.Dtos;

public sealed record UserDto(int Id, string Name, Role Role, string? AvatarUrl = null);

public sealed record ProfileDto(int Id, string Name, string Email, Role Role, string? AvatarUrl);

public sealed record AvatarDto(string AvatarUrl);

public sealed record SoftwareDto(
    int Id,
    string Name,
    string Description,
    string CurrentVersion,
    string RepositoryUrl);

public sealed record CommentDto(int Id, string Text, DateTime CreatedAt, UserDto Author);

public sealed record AttachmentDto(int Id, string FileName, string ContentType, long SizeBytes);

public sealed record NotificationDto(int Id, string Text, DateTime CreatedAt, int TicketId);

public sealed record TicketListItemDto(
    int Id,
    string Title,
    TicketStatus Status,
    Priority Priority,
    int SoftwareId,
    UserDto Author,
    UserDto? Assignee,
    DateTime? Deadline);

public sealed record TicketDetailsDto(
    int Id,
    string Title,
    string Description,
    string StepsToReproduce,
    TicketStatus Status,
    Priority Priority,
    DateTime? Deadline,
    string? CommitOrMergeRequestUrl,
    SoftwareDto Software,
    UserDto Author,
    UserDto? Assignee,
    string? FixedInRelease,
    IReadOnlyList<CommentDto> Comments,
    IReadOnlyList<AttachmentDto> Attachments);

public sealed record AuthResponse(
    int Id,
    string Name,
    string Email,
    Role Role,
    string? AvatarUrl,
    string? Token,
    DateTime? ExpiresAt);

public sealed class EmailRequest
{
    [Required]
    [EmailAddress]
    public string Email { get; init; } = string.Empty;
}

public sealed class ConfirmEmailRequest
{
    [Required]
    [StringLength(200)]
    public string Token { get; init; } = string.Empty;
}

public sealed class ResetPasswordRequest
{
    [Required]
    [StringLength(200)]
    public string Token { get; init; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 8)]
    public string NewPassword { get; init; } = string.Empty;
}

public sealed class ChangePasswordRequest
{
    [Required]
    public string CurrentPassword { get; init; } = string.Empty;

    [Required]
    [StringLength(100, MinimumLength = 8)]
    public string NewPassword { get; init; } = string.Empty;
}