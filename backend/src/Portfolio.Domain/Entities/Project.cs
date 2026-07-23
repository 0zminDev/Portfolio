namespace Portfolio.Domain.Entities;

public class Project
{
    public int Id { get; set; }
    public required string Slug { get; set; }
    public required string Name { get; set; }
    public required string Category { get; set; }
    public required string Description { get; set; }
    public required string RepoPath { get; set; }
    public int SortOrder { get; set; }
}
