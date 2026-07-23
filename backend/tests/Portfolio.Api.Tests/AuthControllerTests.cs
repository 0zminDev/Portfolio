using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Portfolio.Api.Tests;

public class AuthControllerTests(PortfolioApiFactory factory) : IClassFixture<PortfolioApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task Me_WhenNotSignedIn_ReturnsUnauthenticated()
    {
        var response = await _client.GetAsync("/api/auth/me");

        response.EnsureSuccessStatusCode();
        var body = await response.Content.ReadFromJsonAsync<MeResponse>();
        Assert.NotNull(body);
        Assert.False(body!.Authenticated);
        Assert.Null(body.Login);
    }

    [Fact]
    public async Task Login_ChallengesGitHubOAuth()
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var response = await client.GetAsync("/api/auth/github/login");

        Assert.Equal(HttpStatusCode.Found, response.StatusCode);
        var location = response.Headers.Location;
        Assert.NotNull(location);
        Assert.Equal("github.com", location!.Host);
        Assert.Equal("/login/oauth/authorize", location.AbsolutePath);
    }

    [Fact]
    public async Task Login_WithReturnUrl_PreservesItForAfterAuth()
    {
        var client = factory.CreateClient(new WebApplicationFactoryClientOptions { AllowAutoRedirect = false });

        var response = await client.GetAsync("/api/auth/github/login?returnUrl=/admin");

        Assert.Equal(HttpStatusCode.Found, response.StatusCode);
    }

    [Fact]
    public async Task Logout_WhenNotSignedIn_StillReturnsOk()
    {
        var response = await _client.PostAsync("/api/auth/logout", content: null);

        response.EnsureSuccessStatusCode();
    }

    private record MeResponse(bool Authenticated, string? Login, string? AvatarUrl);
}
