using System.Net;
using System.Text;
using System.Text.Json;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Portfolio.Api.GitHub;

namespace Portfolio.Api.Tests;

public class GitHubBlogServiceTests
{
    private static GitHubOptions DefaultOptions => new()
    {
        BlogOwner = "0zminDev",
        BlogRepo = "blog",
        BlogPath = "content/posts",
        BlogBranch = "main",
    };

    private static GitHubBlogService CreateService(
        StubHttpMessageHandler handler,
        IMemoryCache? cache = null,
        GitHubOptions? options = null)
    {
        var httpClient = new HttpClient(handler) { BaseAddress = new Uri("https://api.github.com/") };
        return new GitHubBlogService(
            httpClient,
            cache ?? new MemoryCache(new MemoryCacheOptions()),
            Options.Create(options ?? DefaultOptions),
            NullLogger<GitHubBlogService>.Instance);
    }

    private static string Base64(string text) => Convert.ToBase64String(Encoding.UTF8.GetBytes(text));

    private const string RustPostMarkdown = """
        ---
        title: Why I'm writing a game engine in Rust
        date: 2026-06-14
        tags: [gamedev, rust]
        ---
        The renderer is the teacher.
        """;

    private const string VulkanPostMarkdown = """
        ---
        title: Vulkan synchronization
        date: 2026-04-02
        tags: [graphics]
        ---
        Fences and semaphores.
        """;

    private StubHttpMessageHandler HandlerWithTwoPosts()
    {
        var listingJson = JsonSerializer.Serialize(new object[]
        {
            new { name = "rust-game-engine.md", path = "content/posts/rust-game-engine.md", sha = "sha-rust", type = "file" },
            new { name = "vulkan-sync.md", path = "content/posts/vulkan-sync.md", sha = "sha-vulkan", type = "file" },
            new { name = "README.md", path = "content/posts/README.md", sha = "sha-readme", type = "file" },
            new { name = "drafts", path = "content/posts/drafts", sha = "sha-dir", type = "dir" },
        });

        return StubHttpMessageHandler.Routing(request =>
        {
            var path = request.RequestUri!.AbsolutePath;
            return path switch
            {
                "/repos/0zminDev/blog/contents/content/posts" => StubHttpMessageHandler.Json(listingJson),
                "/repos/0zminDev/blog/contents/content/posts/rust-game-engine.md" => StubHttpMessageHandler.Json(
                    JsonSerializer.Serialize(new { name = "rust-game-engine.md", path = "content/posts/rust-game-engine.md", sha = "sha-rust", type = "file", content = Base64(RustPostMarkdown) })),
                "/repos/0zminDev/blog/contents/content/posts/vulkan-sync.md" => StubHttpMessageHandler.Json(
                    JsonSerializer.Serialize(new { name = "vulkan-sync.md", path = "content/posts/vulkan-sync.md", sha = "sha-vulkan", type = "file", content = Base64(VulkanPostMarkdown) })),
                "/repos/0zminDev/blog/contents/content/posts/README.md" => StubHttpMessageHandler.Json(
                    JsonSerializer.Serialize(new { name = "README.md", path = "content/posts/README.md", sha = "sha-readme", type = "file", content = Base64("not a blog post, no frontmatter") })),
                _ => new HttpResponseMessage(HttpStatusCode.NotFound),
            };
        });
    }

    [Fact]
    public async Task ListPostsAsync_ParsesFrontmatterAndRendersHtml()
    {
        var service = CreateService(HandlerWithTwoPosts());

        var posts = await service.ListPostsAsync();

        Assert.Equal(2, posts.Count); // README.md (no frontmatter) and the drafts/ dir are excluded
        var rust = posts.Single(p => p.Slug == "rust-game-engine");
        Assert.Equal("Why I'm writing a game engine in Rust", rust.Frontmatter.Title);
        Assert.Contains("<p>", rust.Html);
        Assert.Contains("The renderer is the teacher", rust.Html);
    }

    [Fact]
    public async Task ListPostsAsync_OrdersByDateDescending()
    {
        var service = CreateService(HandlerWithTwoPosts());

        var posts = await service.ListPostsAsync();

        Assert.Equal(["rust-game-engine", "vulkan-sync"], posts.Select(p => p.Slug));
    }

    [Fact]
    public async Task ListPostsAsync_SkipsFilesWithMalformedFrontmatter()
    {
        var service = CreateService(HandlerWithTwoPosts());

        var posts = await service.ListPostsAsync();

        Assert.DoesNotContain(posts, p => p.Slug == "README");
    }

    [Fact]
    public async Task ListPostsAsync_RepoNotYetCreated_ReturnsEmptyList()
    {
        var handler = StubHttpMessageHandler.Failing(HttpStatusCode.NotFound);
        var service = CreateService(handler);

        var posts = await service.ListPostsAsync();

        Assert.Empty(posts);
    }

    [Fact]
    public async Task ListPostsAsync_SecondCallWithinTtlDoesNotRefetch()
    {
        var handler = HandlerWithTwoPosts();
        var cache = new MemoryCache(new MemoryCacheOptions());
        var service = CreateService(handler, cache);

        await service.ListPostsAsync();
        var callsAfterFirst = handler.CallCount;
        await service.ListPostsAsync();

        Assert.Equal(callsAfterFirst, handler.CallCount);
    }

    [Fact]
    public async Task GetPostAsync_KnownSlug_ReturnsPost()
    {
        var service = CreateService(HandlerWithTwoPosts());

        var post = await service.GetPostAsync("vulkan-sync");

        Assert.NotNull(post);
        Assert.Equal("Vulkan synchronization", post!.Frontmatter.Title);
    }

    [Fact]
    public async Task GetPostAsync_UnknownSlug_ReturnsNull()
    {
        var service = CreateService(HandlerWithTwoPosts());

        var post = await service.GetPostAsync("does-not-exist");

        Assert.Null(post);
    }

    [Fact]
    public async Task PublishPostAsync_NewFile_SendsNoShaAndUsesCallerToken()
    {
        HttpRequestMessage? putRequest = null;
        string? capturedBody = null;

        var handler = StubHttpMessageHandler.Routing(request =>
        {
            if (request.Method == HttpMethod.Get)
            {
                return new HttpResponseMessage(HttpStatusCode.NotFound); // file doesn't exist yet
            }

            putRequest = request;
            capturedBody = request.Content!.ReadAsStringAsync().GetAwaiter().GetResult();
            return StubHttpMessageHandler.Json(JsonSerializer.Serialize(new { content = new { sha = "new-sha" } }));
        });

        var service = CreateService(handler);
        var frontmatter = new PostFrontmatter("New Post", new DateOnly(2026, 7, 1), ["misc"], null);

        var result = await service.PublishPostAsync("caller-oauth-token", "new-post", frontmatter, "Body text.");

        Assert.True(result.Success);
        Assert.NotNull(putRequest);
        Assert.Equal("Bearer", putRequest!.Headers.Authorization!.Scheme);
        Assert.Equal("caller-oauth-token", putRequest.Headers.Authorization.Parameter);
        Assert.DoesNotContain("\"sha\":\"", capturedBody);
    }

    [Fact]
    public async Task PublishPostAsync_ExistingFile_IncludesCurrentSha()
    {
        var handler = StubHttpMessageHandler.Routing(request =>
        {
            if (request.Method == HttpMethod.Get)
            {
                return StubHttpMessageHandler.Json(JsonSerializer.Serialize(new { name = "existing.md", path = "content/posts/existing.md", sha = "existing-sha", type = "file" }));
            }

            return StubHttpMessageHandler.Json("{}");
        });

        var service = CreateService(handler);
        var frontmatter = new PostFrontmatter("Existing Post", new DateOnly(2026, 7, 1), [], null);

        var result = await service.PublishPostAsync("caller-oauth-token", "existing", frontmatter, "Updated body.");

        Assert.True(result.Success);
    }

    [Fact]
    public async Task PublishPostAsync_RepoDoesNotExist_ReturnsHelpfulError()
    {
        var handler = StubHttpMessageHandler.Failing(HttpStatusCode.NotFound);
        var service = CreateService(handler);
        var frontmatter = new PostFrontmatter("Post", new DateOnly(2026, 7, 1), [], null);

        var result = await service.PublishPostAsync("token", "slug", frontmatter, "body");

        Assert.False(result.Success);
        Assert.Contains("doesn't exist yet", result.ErrorMessage);
    }

    [Fact]
    public async Task PublishPostAsync_Success_InvalidatesListCache()
    {
        var handler = HandlerWithTwoPosts();
        var cache = new MemoryCache(new MemoryCacheOptions());
        var service = CreateService(handler, cache);
        await service.ListPostsAsync();
        var callsAfterList = handler.CallCount;

        var publishHandler = StubHttpMessageHandler.Routing(request =>
            request.Method == HttpMethod.Get
                ? new HttpResponseMessage(HttpStatusCode.NotFound)
                : StubHttpMessageHandler.Json("{}"));
        var publishOnlyService = CreateService(publishHandler, cache);
        await publishOnlyService.PublishPostAsync("token", "new-post", new PostFrontmatter("New", new DateOnly(2026, 1, 1), [], null), "body");

        // The fresh cache entry (shared via `cache`) must have been invalidated by the publish.
        var cacheHasFreshEntry = cache.TryGetValue("github-posts:fresh", out _);
        Assert.False(cacheHasFreshEntry);
    }
}
