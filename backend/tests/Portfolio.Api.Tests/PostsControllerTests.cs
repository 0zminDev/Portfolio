using System.Net;
using System.Net.Http.Json;
using Portfolio.Domain.Dtos;
using Portfolio.Domain.Entities;

namespace Portfolio.Api.Tests;

public class PostsControllerTests(PortfolioApiFactory factory) : IClassFixture<PortfolioApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    private Task SeedPostAsync(string slug, int likeCount = 0) =>
        factory.SeedAsync(db => db.Posts.Add(new Post
        {
            Slug = slug,
            Title = $"Title for {slug}",
            Excerpt = "excerpt",
            Content = "<p>content</p>",
            Tag = "TAG",
            Date = new DateOnly(2026, 1, 1),
            ReadMinutes = 5,
            LikeCount = likeCount,
        }));

    [Fact]
    public async Task GetPosts_ReturnsOkWithSeededPosts()
    {
        await SeedPostAsync("posts-list-test");

        var response = await _client.GetAsync("/api/posts");

        response.EnsureSuccessStatusCode();
        var posts = await response.Content.ReadFromJsonAsync<List<PostSummaryDto>>();
        Assert.NotNull(posts);
        Assert.Contains(posts!, p => p.Slug == "posts-list-test");
    }

    [Fact]
    public async Task GetPost_KnownSlug_ReturnsOk()
    {
        await SeedPostAsync("get-post-test");

        var response = await _client.GetAsync("/api/posts/get-post-test");

        response.EnsureSuccessStatusCode();
        var post = await response.Content.ReadFromJsonAsync<PostDetailDto>();
        Assert.NotNull(post);
        Assert.Equal("get-post-test", post!.Slug);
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
        await SeedPostAsync("add-comment-test");

        var response = await _client.PostAsJsonAsync(
            "/api/posts/add-comment-test/comments",
            new CreateCommentRequest("@integration", "Nice post"));

        response.EnsureSuccessStatusCode();
        var comment = await response.Content.ReadFromJsonAsync<CommentDto>();
        Assert.NotNull(comment);
        Assert.Equal("@integration", comment!.Author);
    }

    [Fact]
    public async Task AddComment_MissingBody_ReturnsBadRequest()
    {
        await SeedPostAsync("add-comment-bad-request-test");

        var response = await _client.PostAsJsonAsync(
            "/api/posts/add-comment-bad-request-test/comments",
            new CreateCommentRequest("@integration", ""));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task ToggleLike_ValidSlug_ReturnsUpdatedCount()
    {
        await SeedPostAsync("toggle-like-test", likeCount: 3);

        var response = await _client.PostAsJsonAsync(
            "/api/posts/toggle-like-test/like",
            new { liked = true });

        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<LikeResponse>();
        Assert.NotNull(body);
        Assert.Equal(4, body!.LikeCount);
    }

    private record LikeResponse(int LikeCount);
}
