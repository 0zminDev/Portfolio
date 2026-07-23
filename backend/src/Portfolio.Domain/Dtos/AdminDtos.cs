namespace Portfolio.Domain.Dtos;

public record AdminPostDto(string Slug, string Title, DateOnly Date, IReadOnlyList<string> Tags, string? Excerpt, string Body);

public record PublishPostRequest(string Title, DateOnly Date, List<string>? Tags, string? Excerpt, string Body);
