using Portfolio.Api.GitHub;

namespace Portfolio.Api.Tests;

/// <summary>Test double that avoids real network calls to the GitHub API.</summary>
public class FakeGitHubBlogService(IReadOnlyList<BlogPostFile>? posts = null) : IGitHubBlogService
{
    public static readonly BlogPostFile RustPost = new(
        "rust-game-engine",
        new PostFrontmatter("Why I'm writing a game engine in Rust", new DateOnly(2026, 6, 14), ["gamedev", "rust"], null),
        "Every time I mention Flux Engine, someone asks the same question.",
        "<p>Every time I mention Flux Engine, someone asks the same question.</p>",
        "sha-rust");

    public static readonly IReadOnlyList<BlogPostFile> DefaultPosts = [RustPost];

    private readonly List<BlogPostFile> _posts = (posts ?? DefaultPosts).ToList();
    public readonly List<(string AccessToken, string Slug, PostFrontmatter Frontmatter, string Body)> PublishCalls = [];

    public Task<IReadOnlyList<BlogPostFile>> ListPostsAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult<IReadOnlyList<BlogPostFile>>(_posts.OrderByDescending(p => p.Frontmatter.Date).ToList());

    public Task<BlogPostFile?> GetPostAsync(string slug, CancellationToken cancellationToken = default) =>
        Task.FromResult(_posts.FirstOrDefault(p => p.Slug == slug));

    public Task<PublishResult> PublishPostAsync(
        string accessToken,
        string slug,
        PostFrontmatter frontmatter,
        string body,
        CancellationToken cancellationToken = default)
    {
        PublishCalls.Add((accessToken, slug, frontmatter, body));

        var post = new BlogPostFile(slug, frontmatter, body, $"<p>{body}</p>", "new-sha");
        _posts.RemoveAll(p => p.Slug == slug);
        _posts.Add(post);

        return Task.FromResult(new PublishResult(true, null, post));
    }
}
