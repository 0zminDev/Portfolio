namespace Portfolio.Api.Auth;

public class GitHubOAuthOptions
{
    public const string SectionName = "GitHubOAuth";

    /// <summary>From a GitHub OAuth App (github.com/settings/developers). Not a secret.</summary>
    public string ClientId { get; set; } = "";

    /// <summary>From the same OAuth App — a real secret, keep out of source control.</summary>
    public string ClientSecret { get; set; } = "";
}
