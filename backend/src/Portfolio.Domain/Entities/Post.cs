namespace Portfolio.Domain.Entities;

/// <summary>
/// Engagement record for a blog post whose actual content (title, date,
/// tags, body) lives in the GitHub blog repo, not here — this row only
/// tracks likes and comments, keyed by the post's slug (the markdown
/// file's name).
/// </summary>
public class Post
{
    public int Id { get; set; }
    public required string Slug { get; set; }
    public int LikeCount { get; set; }

    public List<Comment> Comments { get; set; } = [];
}
