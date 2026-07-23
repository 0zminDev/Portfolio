using System.Net;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Portfolio.Api.GitHub;

namespace Portfolio.Api.Tests;

public class GitHubProjectsServiceTests
{
    private static GitHubProjectsService CreateService(StubHttpMessageHandler handler, IMemoryCache? cache = null)
    {
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://api.github.com/") };
        var options = Options.Create(new GitHubOptions { Username = "0zminDev" });
        return new GitHubProjectsService(httpClient, cache ?? new MemoryCache(new MemoryCacheOptions()), options, NullLogger<GitHubProjectsService>.Instance);
    }

    private const string SampleReposJson = """
        [
          { "name": "liftoff", "full_name": "0zminDev/liftoff", "description": "my own bootloader", "language": "Assembly", "fork": false, "archived": false, "topics": [], "pushed_at": "2026-05-01T00:00:00Z" },
          { "name": "aicc", "full_name": "0zminDev/aicc", "description": null, "language": "Rust", "fork": false, "archived": false, "topics": [], "pushed_at": "2026-06-01T00:00:00Z" },
          { "name": "bun", "full_name": "0zminDev/bun", "description": "a fork of bun", "language": "Rust", "fork": true, "archived": false, "topics": [], "pushed_at": "2026-07-01T00:00:00Z" },
          { "name": "0zminDev", "full_name": "0zminDev/0zminDev", "description": "profile readme", "language": null, "fork": false, "archived": false, "topics": [], "pushed_at": "2026-07-10T00:00:00Z" },
          { "name": "old-thing", "full_name": "0zminDev/old-thing", "description": "archived project", "language": "Go", "fork": false, "archived": true, "topics": [], "pushed_at": "2024-01-01T00:00:00Z" },
          { "name": "cvt", "full_name": "0zminDev/cvt", "description": "cli tool", "language": null, "fork": false, "archived": false, "topics": [], "pushed_at": "2026-04-01T00:00:00Z" }
        ]
        """;

    [Fact]
    public async Task GetProjectsAsync_ExcludesForksArchivedAndProfileRepo()
    {
        var handler = StubHttpMessageHandler.ReturningJson(SampleReposJson);
        var service = CreateService(handler);

        var projects = await service.GetProjectsAsync();

        Assert.Equal(["aicc", "liftoff", "cvt"], projects.Select(p => p.Slug));
    }

    [Fact]
    public async Task GetProjectsAsync_OrdersByMostRecentlyPushedFirst()
    {
        var handler = StubHttpMessageHandler.ReturningJson(SampleReposJson);
        var service = CreateService(handler);

        var projects = await service.GetProjectsAsync();

        Assert.Equal("aicc", projects[0].Slug);
        Assert.Equal("liftoff", projects[1].Slug);
        Assert.Equal("cvt", projects[2].Slug);
    }

    [Fact]
    public async Task GetProjectsAsync_DerivesCategoryFromLanguageWithFallback()
    {
        var handler = StubHttpMessageHandler.ReturningJson(SampleReposJson);
        var service = CreateService(handler);

        var projects = await service.GetProjectsAsync();

        Assert.Equal("RUST", projects.Single(p => p.Slug == "aicc").Category);
        Assert.Equal("REPOSITORY", projects.Single(p => p.Slug == "cvt").Category);
    }

    [Fact]
    public async Task GetProjectsAsync_FallsBackToEmptyDescriptionWhenNull()
    {
        var handler = StubHttpMessageHandler.ReturningJson(SampleReposJson);
        var service = CreateService(handler);

        var projects = await service.GetProjectsAsync();

        Assert.Equal(string.Empty, projects.Single(p => p.Slug == "aicc").Description);
    }

    [Fact]
    public async Task GetProjectsAsync_SecondCallWithinTtlDoesNotHitGitHubAgain()
    {
        var handler = StubHttpMessageHandler.ReturningJson(SampleReposJson);
        var cache = new MemoryCache(new MemoryCacheOptions());
        var service = CreateService(handler, cache);

        await service.GetProjectsAsync();
        await service.GetProjectsAsync();

        Assert.Equal(1, handler.CallCount);
    }

    [Fact]
    public async Task GetProjectsAsync_OnFailure_ServesLastKnownGoodResult()
    {
        var handler = StubHttpMessageHandler.ReturningJson(SampleReposJson);
        var cache = new MemoryCache(new MemoryCacheOptions());
        var service = CreateService(handler, cache);
        var firstResult = await service.GetProjectsAsync();

        // Force the fresh cache entry to expire, then make GitHub start failing.
        cache.Remove("github-projects:fresh");
        handler.FailNextRequestsWith(HttpStatusCode.ServiceUnavailable);

        var secondResult = await service.GetProjectsAsync();

        Assert.Equal(firstResult, secondResult);
    }

    [Fact]
    public async Task GetProjectsAsync_OnFailureWithNoCache_ReturnsEmpty()
    {
        var handler = StubHttpMessageHandler.Failing(HttpStatusCode.ServiceUnavailable);
        var service = CreateService(handler);

        var projects = await service.GetProjectsAsync();

        Assert.Empty(projects);
    }
}
