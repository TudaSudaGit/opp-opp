namespace bugtracker.Entities;

public sealed class Notification
{
    public int Id { get; set; }

    public string Text { get; set; } = string.Empty;

    public DateTime CreatedAt { get; set; }

    public int UserId { get; set; }

    public User User { get; set; } = null!;

    public int TicketId { get; set; }

    public Ticket Ticket { get; set; } = null!;
}