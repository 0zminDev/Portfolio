namespace Portfolio.Api.GitHub;

public class GitHubOptions
{
    public const string SectionName = "GitHub";

    public string Username { get; set; } = "0zminDev";

    /// <summary>
    /// Personal access token, used to raise the GitHub API rate limit from
    /// 60 to 5,000 requests/hour for read-only calls (the public Projects
    /// and Blog listings). Read from configuration (GitHub:Token) or, as a
    /// fallback, the plain GITHUB_TOKEN environment variable — never
    /// committed to source. Publishing posts uses the signed-in admin's own
    /// OAuth token instead, not this one.
    /// </summary>
    public string? Token { get; set; }

    public string BlogOwner { get; set; } = "0zminDev";
    public string BlogRepo { get; set; } = "blog";
    public string BlogPath { get; set; } = "content/posts";
    public string BlogBranch { get; set; } = "main";
}
