using System.Text.Json.Serialization;

namespace Portfolio.Api.GitHub;

/// <summary>Shape of a GitHub Contents API entry (either a directory listing item or a single file).</summary>
public class GitHubContentEntry
{
    [JsonPropertyName("name")]
    public required string Name { get; set; }

    [JsonPropertyName("path")]
    public required string Path { get; set; }

    [JsonPropertyName("sha")]
    public required string Sha { get; set; }

    [JsonPropertyName("type")]
    public required string Type { get; set; }

    [JsonPropertyName("content")]
    public string? Content { get; set; }
}
