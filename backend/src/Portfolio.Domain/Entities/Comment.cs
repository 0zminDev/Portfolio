namespace Portfolio.Domain.Entities;

public class Comment
{
    public int Id { get; set; }
    public int PostId { get; set; }
    public Post? Post { get; set; }
    public required string Author { get; set; }
    public required string Body { get; set; }
    public DateOnly CreatedAt { get; set; }
    public int LikeCount { get; set; }
    public bool IsAuthor { get; set; }
    public int? ParentCommentId { get; set; }
}
