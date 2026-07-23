using System.Net.Http.Headers;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;
using Portfolio.Domain.Dtos;

namespace Portfolio.Api.GitHub;

/// <summary>
/// Fetches the portfolio's project list live from the GitHub REST API
/// (public repos owned by <see cref="GitHubOptions.Username"/>), rather than
/// from seeded/static data. Results are cached briefly to keep pages fast
/// and stay well under GitHub's rate limit; if a fetch fails, the last
/// successful result is served instead of an error.
/// </summary>
public class GitHubProjectsService : IGitHubProjectsService
{
    private const string FreshCacheKey = "github-projects:fresh";
    private const string StaleCacheKey = "github-projects:stale";
    private static readonly TimeSpan FreshTtl = TimeSpan.FromMinutes(10);
    private static readonly TimeSpan StaleTtl = TimeSpan.FromHours(24);

    private readonly HttpClient _httpClient;
    private readonly IMemoryCache _cache;
    private readonly GitHubOptions _options;
    private readonly ILogger<GitHubProjectsService> _logger;

    public GitHubProjectsService(
        HttpClient httpClient,
        IMemoryCache cache,
        IOptions<GitHubOptions> options,
        ILogger<GitHubProjectsService> logger)
    {
        _httpClient = httpClient;
        _cache = cache;
        _options = options.Value;
        _logger = logger;
    }

    public async Task<IReadOnlyList<ProjectDto>> GetProjectsAsync(CancellationToken cancellationToken = default)
    {
        if (_cache.TryGetValue(FreshCacheKey, out IReadOnlyList<ProjectDto>? fresh) && fresh is not null)
        {
            return fresh;
        }

        try
        {
            var projects = await FetchFromGitHubAsync(cancellationToken);
            _cache.Set(FreshCacheKey, projects, FreshTtl);
            _cache.Set(StaleCacheKey, projects, StaleTtl);
            return projects;
        }
        catch (Exception ex) when (ex is HttpRequestException or TaskCanceledException)
        {
            _logger.LogWarning(ex, "Failed to fetch repos from GitHub for user {Username}", _options.Username);

            if (_cache.TryGetValue(StaleCacheKey, out IReadOnlyList<ProjectDto>? stale) && stale is not null)
            {
                return stale;
            }

            return [];
        }
    }

    private async Task<IReadOnlyList<ProjectDto>> FetchFromGitHubAsync(CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(
            HttpMethod.Get,
            $"users/{Uri.EscapeDataString(_options.Username)}/repos?per_page=100&sort=pushed");

        if (!string.IsNullOrWhiteSpace(_options.Token))
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _options.Token);
        }

        using var response = await _httpClient.SendAsync(request, cancellationToken);
        response.EnsureSuccessStatusCode();

        var repos = await response.Content.ReadFromJsonAsync<List<GitHubRepoResponse>>(cancellationToken: cancellationToken)
                    ?? [];

        return repos
            .Where(r => !r.Fork && !r.Archived)
            .Where(r => !string.Equals(r.Name, _options.Username, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(r => r.PushedAt)
            .Select(ToProjectDto)
            .ToList();
    }

    private static ProjectDto ToProjectDto(GitHubRepoResponse repo) => new(
        Slug: repo.Name.ToLowerInvariant(),
        Name: repo.Name.ToUpperInvariant(),
        Category: DeriveCategory(repo),
        Description: repo.Description ?? string.Empty,
        RepoPath: repo.FullName);

    private static string DeriveCategory(GitHubRepoResponse repo)
    {
        var parts = new List<string>();
        if (!string.IsNullOrWhiteSpace(repo.Language))
        {
            parts.Add(repo.Language.ToUpperInvariant());
        }
        parts.AddRange(repo.Topics.Select(t => t.ToUpperInvariant()));

        return parts.Count > 0 ? string.Join(" · ", parts) : "REPOSITORY";
    }
}
