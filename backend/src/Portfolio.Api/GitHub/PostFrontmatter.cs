namespace Portfolio.Api.GitHub;

public record PostFrontmatter(string Title, DateOnly Date, IReadOnlyList<string> Tags, string? Excerpt);

public record ParsedMarkdownFile(PostFrontmatter Frontmatter, string Body);
