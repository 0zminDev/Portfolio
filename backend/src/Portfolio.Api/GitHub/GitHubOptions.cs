namespace Portfolio.Api.GitHub;

public class GitHubOptions
{
    public const string SectionName = "GitHub";

    public string Username { get; set; } = "0zminDev";

    /// <summary>
    /// Personal access token, used to raise the GitHub API rate limit from
    /// 60 to 5,000 requests/hour. Read from configuration (GitHub:Token) or,
    /// as a fallback, the plain GITHUB_TOKEN environment variable — never
    /// committed to source.
    /// </summary>
    public string? Token { get; set; }
}
