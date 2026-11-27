namespace bugtracker.Entities;

public sealed class Software
{
    public int Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string CurrentVersion { get; set; } = string.Empty;

    public string RepositoryUrl { get; set; } = string.Empty;

    public List<Release> Releases { get; set; } = [];

    public List<Ticket> Tickets { get; set; } = [];
}