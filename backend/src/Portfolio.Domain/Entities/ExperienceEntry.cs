namespace Portfolio.Domain.Entities;

public class ExperienceEntry
{
    public int Id { get; set; }
    public required string Title { get; set; }
    public required string Organization { get; set; }
    public required string Period { get; set; }
    public List<string> Bullets { get; set; } = [];
    public int SortOrder { get; set; }
}
