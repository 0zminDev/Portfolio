using System.Net;
using System.Net.Http.Json;
using Portfolio.Domain.Dtos;

namespace Portfolio.Api.Tests;

public class AdminControllerTests(PortfolioApiFactory factory) : IClassFixture<PortfolioApiFactory>
{
    private const string SiteOwnerLogin = "0zminDev"; // matches appsettings.json's GitHub:Username default

    private HttpClient ClientAs(string? login, string? accessToken = null)
    {
        var client = factory.CreateClient();
        if (login is not null)
        {
            client.DefaultRequestHeaders.Add(TestAuthHandler.LoginHeader, login);
        }
        if (accessToken is not null)
        {
            client.DefaultRequestHeaders.Add(TestAuthHandler.TokenHeader, accessToken);
        }
        return client;
    }

    [Fact]
    public async Task GetPosts_NotSignedIn_ReturnsUnauthorized()
    {
        var response = await ClientAs(null).GetAsync("/api/admin/posts");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task GetPosts_SignedInAsSomeoneElse_ReturnsForbidden()
    {
        var response = await ClientAs("someone-else").GetAsync("/api/admin/posts");

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task GetPosts_SignedInAsOwner_ReturnsOk()
    {
        var response = await ClientAs(SiteOwnerLogin).GetAsync("/api/admin/posts");

        response.EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task PublishPost_NotSignedIn_ReturnsUnauthorized()
    {
        var response = await ClientAs(null).PutAsJsonAsync(
            "/api/admin/posts/new-post",
            new PublishPostRequest("Title", new DateOnly(2026, 1, 1), ["tag"], null, "Body"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task PublishPost_SignedInAsSomeoneElse_ReturnsForbidden()
    {
        var response = await ClientAs("someone-else", "some-token").PutAsJsonAsync(
            "/api/admin/posts/new-post",
            new PublishPostRequest("Title", new DateOnly(2026, 1, 1), ["tag"], null, "Body"));

        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
    }

    [Fact]
    public async Task PublishPost_SignedInAsOwnerWithoutToken_ReturnsUnauthorized()
    {
        var response = await ClientAs(SiteOwnerLogin).PutAsJsonAsync(
            "/api/admin/posts/new-post",
            new PublishPostRequest("Title", new DateOnly(2026, 1, 1), ["tag"], null, "Body"));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task PublishPost_MissingTitle_ReturnsBadRequest()
    {
        var response = await ClientAs(SiteOwnerLogin, "gh-token").PutAsJsonAsync(
            "/api/admin/posts/new-post",
            new PublishPostRequest("", new DateOnly(2026, 1, 1), [], null, "Body"));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task PublishPost_SignedInAsOwnerWithToken_CommitsToGitHubAndReturnsPost()
    {
        var response = await ClientAs(SiteOwnerLogin, "gh-token").PutAsJsonAsync(
            "/api/admin/posts/brand-new-post",
            new PublishPostRequest("Brand New Post", new DateOnly(2026, 7, 20), ["misc"], "an excerpt", "The body."));

        response.EnsureSuccessStatusCode();
        var post = await response.Content.ReadFromJsonAsync<AdminPostDto>();
        Assert.NotNull(post);
        Assert.Equal("brand-new-post", post!.Slug);
        Assert.Equal("Brand New Post", post.Title);
    }
}
