using System.Net;
using System.Net.Http.Json;
using Portfolio.Domain.Dtos;

namespace Portfolio.Api.Tests;

public class PostsControllerTests(PortfolioApiFactory factory) : IClassFixture<PortfolioApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();
    private const string KnownSlug = "rust-game-engine"; // the only post FakeGitHubBlogService knows about

    [Fact]
    public async Task GetPosts_ReturnsOkWithGitHubBackedPosts()
    {
        var response = await _client.GetAsync("/api/posts");

        response.EnsureSuccessStatusCode();
        var posts = await response.Content.ReadFromJsonAsync<List<PostSummaryDto>>();
        Assert.NotNull(posts);
        Assert.Contains(posts!, p => p.Slug == KnownSlug);
    }

    [Fact]
    public async Task GetPost_KnownSlug_ReturnsOk()
    {
        var response = await _client.GetAsync($"/api/posts/{KnownSlug}");

        response.EnsureSuccessStatusCode();
        var post = await response.Content.ReadFromJsonAsync<PostDetailDto>();
        Assert.NotNull(post);
        Assert.Equal(KnownSlug, post!.Slug);
    }

    [Fact]
    public async Task GetPost_UnknownSlug_ReturnsNotFound()
    {
        var response = await _client.GetAsync("/api/posts/nope");

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task AddComment_ValidRequest_ReturnsOkWithComment()
    {
        var response = await _client.PostAsJsonAsync(
            $"/api/posts/{KnownSlug}/comments",
            new CreateCommentRequest("@integration", "Nice post"));

        response.EnsureSuccessStatusCode();
        var comment = await response.Content.ReadFromJsonAsync<CommentDto>();
        Assert.NotNull(comment);
        Assert.Equal("@integration", comment!.Author);
    }

    [Fact]
    public async Task AddComment_UnknownSlug_ReturnsNotFound()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/posts/does-not-exist/comments",
            new CreateCommentRequest("@integration", "Nice post"));

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    [Fact]
    public async Task AddComment_MissingBody_ReturnsBadRequest()
    {
        var response = await _client.PostAsJsonAsync(
            $"/api/posts/{KnownSlug}/comments",
            new CreateCommentRequest("@integration", ""));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ToggleLike_ValidSlug_IncrementsCountByOne()
    {
        var before = await _client.GetFromJsonAsync<PostDetailDto>($"/api/posts/{KnownSlug}");

        var response = await _client.PostAsJsonAsync($"/api/posts/{KnownSlug}/like", new { liked = true });

        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<LikeResponse>();
        Assert.NotNull(body);
        Assert.Equal(before!.LikeCount + 1, body!.LikeCount);
    }

    [Fact]
    public async Task ToggleLike_UnknownSlug_ReturnsNotFound()
    {
        var response = await _client.PostAsJsonAsync("/api/posts/does-not-exist/like", new { liked = true });

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);
    }

    private record LikeResponse(int LikeCount);
}
