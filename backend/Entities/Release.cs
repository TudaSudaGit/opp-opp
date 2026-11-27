namespace bugtracker.Entities;

public sealed class Release
{
    public int Id { get; set; }

    public string Version { get; set; } = string.Empty;

    public int SoftwareId { get; set; }

    public Software Software { get; set; } = null!;

    public List<Ticket> Tickets { get; set; } = [];
}