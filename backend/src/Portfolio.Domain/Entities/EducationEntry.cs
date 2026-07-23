namespace Portfolio.Domain.Entities;

public class EducationEntry
{
    public int Id { get; set; }
    public required string Degree { get; set; }
    public required string Institution { get; set; }
    public required string Status { get; set; }
    public int SortOrder { get; set; }
}
