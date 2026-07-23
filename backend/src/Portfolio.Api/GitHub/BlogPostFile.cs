namespace Portfolio.Api.GitHub;

public record BlogPostFile(string Slug, PostFrontmatter Frontmatter, string Body, string Html, string? Sha);

public record PublishResult(bool Success, string? ErrorMessage, BlogPostFile? Post);
