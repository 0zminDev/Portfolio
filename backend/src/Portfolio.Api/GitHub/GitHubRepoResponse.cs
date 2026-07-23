using System.Text.Json.Serialization;

namespace Portfolio.Api.GitHub;

/// <summary>Minimal shape of a GitHub REST API repo object — only the fields we use.</summary>
public class GitHubRepoResponse
{
    [JsonPropertyName("name")]
    public required string Name { get; set; }

    [JsonPropertyName("full_name")]
    public required string FullName { get; set; }

    [JsonPropertyName("description")]
    public string? Description { get; set; }

    [JsonPropertyName("language")]
    public string? Language { get; set; }

    [JsonPropertyName("fork")]
    public bool Fork { get; set; }

    [JsonPropertyName("archived")]
    public bool Archived { get; set; }

    [JsonPropertyName("topics")]
    public List<string> Topics { get; set; } = [];

    [JsonPropertyName("pushed_at")]
    public DateTimeOffset PushedAt { get; set; }
}
