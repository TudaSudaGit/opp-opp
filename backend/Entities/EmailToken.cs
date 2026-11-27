using bugtracker.Enums;

namespace bugtracker.Entities;

public sealed class EmailToken
{
    public int Id { get; set; }

    public string TokenHash { get; set; } = string.Empty;

    public EmailTokenPurpose Purpose { get; set; }

    public DateTime ExpiresAt { get; set; }

    public DateTime? UsedAt { get; set; }

    public int UserId { get; set; }

    public User User { get; set; } = null!;
}