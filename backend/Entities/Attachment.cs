namespace bugtracker.Entities;

public sealed class Attachment
{
    public int Id { get; set; }

    public string FileName { get; set; } = string.Empty;

    public string StorageKey { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;

    public long SizeBytes { get; set; }

    public int TicketId { get; set; }

    public Ticket Ticket { get; set; } = null!;
}