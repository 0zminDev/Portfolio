namespace Portfolio.Domain.Entities;

public class SkillGroup
{
    public int Id { get; set; }
    public required string Name { get; set; }
    public List<string> Skills { get; set; } = [];
    public int SortOrder { get; set; }
}
