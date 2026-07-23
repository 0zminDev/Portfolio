using System.Net;
using System.Net.Http.Json;
using Portfolio.Domain.Dtos;

namespace Portfolio.Api.Tests;

public class PostsControllerTests(PortfolioApiFactory factory) : IClassFixture<PortfolioApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task GetPosts_ReturnsOkWithSeededPosts()
    {
        var response = await _client.GetAsync("/api/posts");

        response.EnsureSuccessStatusCode();
        var posts = await response.Content.ReadFromJsonAsync<List<PostSummaryDto>>();
        Assert.NotNull(posts);
        Assert.NotEmpty(posts!);
    }

    [Fact]
    public async Task GetPost_KnownSlug_ReturnsOk()
    {
        var response = await _client.GetAsync("/api/posts/rust-game-engine");

        response.EnsureSuccessStatusCode();
        var post = await response.Content.ReadFromJsonAsync<PostDetailDto>();
        Assert.NotNull(post);
        Assert.Equal("rust-game-engine", post!.Slug);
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
            "/api/posts/rust-game-engine/comments",
            new CreateCommentRequest("@integration", "Nice post"));

        response.EnsureSuccessStatusCode();
        var comment = await response.Content.ReadFromJsonAsync<CommentDto>();
        Assert.NotNull(comment);
        Assert.Equal("@integration", comment!.Author);
    }

    [Fact]
    public async Task AddComment_MissingBody_ReturnsBadRequest()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/posts/rust-game-engine/comments",
            new CreateCommentRequest("@integration", ""));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ToggleLike_ValidSlug_ReturnsUpdatedCount()
    {
        var response = await _client.PostAsJsonAsync(
            "/api/posts/ef-core-query-pitfalls/like",
            new { liked = true });

        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<LikeResponse>();
        Assert.NotNull(body);
        Assert.True(body!.LikeCount >= 1);
    }

    private record LikeResponse(int LikeCount);
}
