using bugtracker.Enums;

namespace bugtracker.Entities;

public sealed class Ticket
{
    public int Id { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string StepsToReproduce { get; set; } = string.Empty;

    public DateTime? Deadline { get; set; }

    public string? CommitOrMergeRequestUrl { get; set; }

    public TicketStatus Status { get; set; }

    public Priority Priority { get; set; }

    public int SoftwareId { get; set; }

    public Software Software { get; set; } = null!;

    public int AuthorId { get; set; }

    public User Author { get; set; } = null!;

    public int? AssigneeId { get; set; }

    public User? Assignee { get; set; }

    public int? ReleaseId { get; set; }

    public Release? Release { get; set; }

    public List<Comment> Comments { get; set; } = [];

    public List<Attachment> Attachments { get; set; } = [];
}