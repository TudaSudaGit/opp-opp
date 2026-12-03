using bugtracker.Enums;

namespace bugtracker.Entities;

public sealed class User
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string PasswordHash { get; set; } = string.Empty;

    public Role Role { get; set; }
    public ApprovalStatus ApprovalStatus { get; set; }
        = bugtracker.Enums.ApprovalStatus.Pending;

    public int? ReviewedById { get; set; }

    public DateTime? ReviewedAt { get; set; }

    public string? AvatarKey { get; set; }

    public bool EmailConfirmed { get; set; }
}