namespace Portfolio.Api.GitHub;

public interface IGitHubBlogService
{
    Task<IReadOnlyList<BlogPostFile>> ListPostsAsync(CancellationToken cancellationToken = default);

    Task<BlogPostFile?> GetPostAsync(string slug, CancellationToken cancellationToken = default);

    Task<PublishResult> PublishPostAsync(
        string accessToken,
        string slug,
        PostFrontmatter frontmatter,
        string body,
        CancellationToken cancellationToken = default);
}
