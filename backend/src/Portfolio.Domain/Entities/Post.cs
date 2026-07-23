namespace Portfolio.Domain.Entities;

public class Post
{
    public int Id { get; set; }
    public required string Slug { get; set; }
    public required string Title { get; set; }
    public required string Excerpt { get; set; }
    public required string Content { get; set; }
    public required string Tag { get; set; }
    public DateOnly Date { get; set; }
    public int ReadMinutes { get; set; }
    public int LikeCount { get; set; }

    public List<Comment> Comments { get; set; } = [];
}
