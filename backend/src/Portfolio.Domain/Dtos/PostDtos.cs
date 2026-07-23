namespace Portfolio.Domain.Dtos;

public record PostSummaryDto(string Slug, string Title, string Excerpt, string Tag, DateOnly Date, int ReadMinutes);

public record PostDetailDto(
    string Slug,
    string Title,
    string Content,
    string Tag,
    DateOnly Date,
    int ReadMinutes,
    int LikeCount,
    IReadOnlyList<CommentDto> Comments);

public record CommentDto(
    int Id,
    string Author,
    string Body,
    DateOnly CreatedAt,
    int LikeCount,
    bool IsAuthor,
    int? ParentCommentId);

public record CreateCommentRequest(string Author, string Body);
