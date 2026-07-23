using System.Globalization;

namespace Portfolio.Api.GitHub;

/// <summary>
/// Parses the small flat YAML-like frontmatter block used by blog post
/// markdown files:
/// <code>
/// ---
/// title: Post title
/// date: 2026-06-14
/// tags: [gamedev, rust]
/// excerpt: optional short summary
/// ---
/// Body markdown starts here.
/// </code>
/// This intentionally hand-rolls parsing for a handful of flat scalar/array
/// fields rather than pulling in a full YAML library.
/// </summary>
public static class FrontmatterParser
{
    private const string Delimiter = "---";

    public static bool TryParse(string raw, out ParsedMarkdownFile? result)
    {
        result = null;

        var normalized = raw.Replace("\r\n", "\n").TrimStart('\n');
        var lines = normalized.Split('\n');

        if (lines.Length == 0 || lines[0].Trim() != Delimiter)
        {
            return false;
        }

        var closingIndex = -1;
        for (var i = 1; i < lines.Length; i++)
        {
            if (lines[i].Trim() == Delimiter)
            {
                closingIndex = i;
                break;
            }
        }

        if (closingIndex < 0)
        {
            return false;
        }

        var fields = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        for (var i = 1; i < closingIndex; i++)
        {
            var line = lines[i];
            var separatorIndex = line.IndexOf(':');
            if (separatorIndex <= 0)
            {
                continue;
            }

            var key = line[..separatorIndex].Trim();
            var value = line[(separatorIndex + 1)..].Trim();
            fields[key] = value;
        }

        if (!fields.TryGetValue("title", out var title) || string.IsNullOrWhiteSpace(title))
        {
            return false;
        }

        if (!fields.TryGetValue("date", out var dateRaw) ||
            !DateOnly.TryParseExact(dateRaw, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out var date))
        {
            return false;
        }

        var tags = fields.TryGetValue("tags", out var tagsRaw) ? ParseTags(tagsRaw) : [];
        var excerpt = fields.GetValueOrDefault("excerpt");

        var body = string.Join('\n', lines.Skip(closingIndex + 1)).TrimStart('\n');

        result = new ParsedMarkdownFile(new PostFrontmatter(title, date, tags, excerpt), body);
        return true;
    }

    public static string Format(PostFrontmatter frontmatter, string body)
    {
        var tags = string.Join(", ", frontmatter.Tags);
        var excerptLine = string.IsNullOrWhiteSpace(frontmatter.Excerpt) ? "" : $"excerpt: {frontmatter.Excerpt}\n";

        return $"""
            ---
            title: {frontmatter.Title}
            date: {frontmatter.Date:yyyy-MM-dd}
            tags: [{tags}]
            {excerptLine}---
            {body.TrimEnd()}

            """;
    }

    private static List<string> ParseTags(string raw)
    {
        var trimmed = raw.Trim().Trim('[', ']');
        if (string.IsNullOrWhiteSpace(trimmed))
        {
            return [];
        }

        return trimmed
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .ToList();
    }
}
