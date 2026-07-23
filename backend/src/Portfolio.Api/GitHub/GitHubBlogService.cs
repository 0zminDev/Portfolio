using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using Markdig;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace Portfolio.Api.GitHub;

/// <summary>
/// Reads blog posts from markdown files in a GitHub repo (the design's "the
/// repo is the CMS" concept) and publishes new/updated posts back to it via
/// the Contents API. Listings are cached like <see cref="GitHubProjectsService"/>;
/// an absent repo/path is treated as "no posts yet" rather than an error.
/// </summary>
public class GitHubBlogService : IGitHubBlogService
{
    private const string FreshCacheKey = "github-posts:fresh";
    private const string StaleCacheKey = "github-posts:stale";
    private static readonly TimeSpan FreshTtl = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan StaleTtl = TimeSpan.FromHours(24);

    private readonly HttpClient _httpClient;
    private readonly IMemoryCache _cache;
    private readonly GitHubOptions _options;
    private readonly ILogger<GitHubBlogService> _logger;

    public GitHubBlogService(
        HttpClient httpClient,
        IMemoryCache cache,
        IOptions<GitHubOptions> options,
        ILogger<GitHubBlogService> logger)
    {
        _httpClient = httpClient;
        _cache = cache;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<IReadOnlyList<BlogPostFile>> ListPostsAsync(CancellationToken cancellationToken = default)
    {
        if (_cache.TryGetValue(FreshCacheKey, out IReadOnlyList<BlogPostFile>? fresh) && fresh is not null)
        {
            return fresh;
        }

        try
        {
            var posts = await FetchAllPostsAsync(cancellationToken);
            _cache.Set(FreshCacheKey, posts, FreshTtl);
            _cache.Set(StaleCacheKey, posts, StaleTtl);
            return posts;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(ex, "Failed to fetch blog posts from {Owner}/{Repo}", _options.BlogOwner, _options.BlogRepo);

            if (_cache.TryGetValue(StaleCacheKey, out IReadOnlyList<BlogPostFile>? stale) && stale is not null)
            {
                return stale;
            }

            return [];
        }
    }

    public async Task<BlogPostFile?> GetPostAsync(string slug, CancellationToken cancellationToken = default)
    {
        var posts = await ListPostsAsync(cancellationToken);
        return posts.FirstOrDefault(p => string.Equals(p.Slug, slug, StringComparison.OrdinalIgnoreCase));
    }

    public async Task<PublishResult> PublishPostAsync(
        string accessToken,
        string slug,
        PostFrontmatter frontmatter,
        string body,
        CancellationToken cancellationToken = default)
    {
        var filePath = $"{_options.BlogPath}/{slug}.md";
        var existingSha = await TryGetFileShaAsync(filePath, accessToken, cancellationToken);
        var markdown = FrontmatterParser.Format(frontmatter, body);
        var contentBase64 = Convert.ToBase64String(Encoding.UTF8.GetBytes(markdown));

        using var request = new HttpRequestMessage(
            HttpMethod.Put,
            $"repos/{_options.BlogOwner}/{_options.BlogRepo}/contents/{filePath}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
        request.Content = JsonContent.Create(new
        {
            message = $"post: {slug}",
            content = contentBase64,
            sha = existingSha,
            branch = _options.BlogBranch,
        });

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
            var message = response.StatusCode == HttpStatusCode.NotFound
                ? $"Repo {_options.BlogOwner}/{_options.BlogRepo} doesn't exist yet — create it on GitHub first."
                : $"GitHub returned {(int)response.StatusCode}: {errorBody}";
            _logger.LogWarning("Failed to publish post {Slug}: {Message}", slug, message);
            return new PublishResult(false, message, null);
        }

        _cache.Remove(FreshCacheKey);
        var html = Markdown.ToHtml(body);
        var post = new BlogPostFile(slug, frontmatter, body, html, null);
        return new PublishResult(true, null, post);
    }

    private async Task<string?> TryGetFileShaAsync(string filePath, string accessToken, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"repos/{_options.BlogOwner}/{_options.BlogRepo}/contents/{filePath}?ref={_options.BlogBranch}");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            return null;
        }

        var entry = await response.Content.ReadFromJsonAsync<GitHubContentEntry>(cancellationToken: cancellationToken);
        return entry?.Sha;
    }

    private async Task<IReadOnlyList<BlogPostFile>> FetchAllPostsAsync(CancellationToken cancellationToken)
    {
        using var listRequest = BuildRequest(
            $"repos/{_options.BlogOwner}/{_options.BlogRepo}/contents/{_options.BlogPath}?ref={_options.BlogBranch}");

        using var listResponse = await _httpClient.SendAsync(listRequest, cancellationToken);
        if (listResponse.StatusCode == HttpStatusCode.NotFound)
        {
            // The blog repo or content path doesn't exist yet — treat as "no posts", not an error.
            return [];
        }
        listResponse.EnsureSuccessStatusCode();

        var entries = await listResponse.Content.ReadFromJsonAsync<List<GitHubContentEntry>>(cancellationToken: cancellationToken)
                      ?? [];
        var markdownFiles = entries.Where(e => e.Type == "file" && e.Name.EndsWith(".md", StringComparison.OrdinalIgnoreCase));

        var posts = new List<BlogPostFile>();
        foreach (var entry in markdownFiles)
        {
            var post = await FetchPostAsync(entry, cancellationToken);
            if (post is not null)
            {
                posts.Add(post);
            }
        }

        return posts.OrderByDescending(p => p.Frontmatter.Date).ToList();
    }

    private async Task<BlogPostFile?> FetchPostAsync(GitHubContentEntry entry, CancellationToken cancellationToken)
    {
        using var request = BuildRequest($"repos/{_options.BlogOwner}/{_options.BlogRepo}/contents/{entry.Path}?ref={_options.BlogBranch}");
        using var response = await _httpClient.SendAsync(request, cancellationToken);
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("Failed to fetch blog post file {Path}: {Status}", entry.Path, response.StatusCode);
            return null;
        }

        var file = await response.Content.ReadFromJsonAsync<GitHubContentEntry>(cancellationToken: cancellationToken);
        if (file?.Content is null)
        {
            return null;
        }

        var raw = Encoding.UTF8.GetString(Convert.FromBase64String(file.Content.Replace("\n", "")));
        if (!FrontmatterParser.TryParse(raw, out var parsed) || parsed is null)
        {
            _logger.LogWarning("Skipping {Path}: malformed or missing frontmatter", entry.Path);
            return null;
        }

        var slug = entry.Name[..^3]; // strip ".md"
        var html = Markdown.ToHtml(parsed.Body);
        return new BlogPostFile(slug, parsed.Frontmatter, parsed.Body, html, entry.Sha);
    }

    private HttpRequestMessage BuildRequest(string relativeUrl)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, relativeUrl);
        if (!string.IsNullOrWhiteSpace(_options.Token))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.Token);
        }
        return request;
    }
}
