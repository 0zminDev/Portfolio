using Portfolio.Api.GitHub;

namespace Portfolio.Api.Tests;

public class FrontmatterParserTests
{
    private const string ValidFile = """
        ---
        title: Why I'm writing a game engine in Rust instead of using one
        date: 2026-06-14
        tags: [gamedev, rust]
        excerpt: On learning things all the way down.
        ---
        Every time I mention Flux Engine, someone asks the same question.

        ## The renderer is the teacher

        Vulkan doesn't let you be vague.
        """;

    [Fact]
    public void TryParse_ValidFile_ExtractsFrontmatterAndBody()
    {
        var ok = FrontmatterParser.TryParse(ValidFile, out var result);

        Assert.True(ok);
        Assert.NotNull(result);
        Assert.Equal("Why I'm writing a game engine in Rust instead of using one", result!.Frontmatter.Title);
        Assert.Equal(new DateOnly(2026, 6, 14), result.Frontmatter.Date);
        Assert.Equal(["gamedev", "rust"], result.Frontmatter.Tags);
        Assert.Equal("On learning things all the way down.", result.Frontmatter.Excerpt);
        Assert.StartsWith("Every time I mention Flux Engine", result.Body);
        Assert.Contains("## The renderer is the teacher", result.Body);
    }

    [Fact]
    public void TryParse_MissingOpeningDelimiter_ReturnsFalse()
    {
        var ok = FrontmatterParser.TryParse("title: no delimiter\nHello", out var result);

        Assert.False(ok);
        Assert.Null(result);
    }

    [Fact]
    public void TryParse_MissingClosingDelimiter_ReturnsFalse()
    {
        const string raw = """
            ---
            title: Never closed
            date: 2026-01-01
            Body text
            """;

        var ok = FrontmatterParser.TryParse(raw, out var result);

        Assert.False(ok);
        Assert.Null(result);
    }

    [Fact]
    public void TryParse_MissingTitle_ReturnsFalse()
    {
        const string raw = """
            ---
            date: 2026-01-01
            ---
            Body
            """;

        var ok = FrontmatterParser.TryParse(raw, out _);

        Assert.False(ok);
    }

    [Fact]
    public void TryParse_InvalidDate_ReturnsFalse()
    {
        const string raw = """
            ---
            title: Bad date
            date: not-a-date
            ---
            Body
            """;

        var ok = FrontmatterParser.TryParse(raw, out _);

        Assert.False(ok);
    }

    [Fact]
    public void TryParse_NoTags_DefaultsToEmptyList()
    {
        const string raw = """
            ---
            title: No tags here
            date: 2026-01-01
            ---
            Body
            """;

        var ok = FrontmatterParser.TryParse(raw, out var result);

        Assert.True(ok);
        Assert.Empty(result!.Frontmatter.Tags);
    }

    [Fact]
    public void Format_ThenParse_RoundTrips()
    {
        var frontmatter = new PostFrontmatter("Round Trip Post", new DateOnly(2026, 3, 4), ["a", "b"], "an excerpt");
        var formatted = FrontmatterParser.Format(frontmatter, "Body content here.");

        var ok = FrontmatterParser.TryParse(formatted, out var result);

        Assert.True(ok);
        Assert.Equal(frontmatter.Title, result!.Frontmatter.Title);
        Assert.Equal(frontmatter.Date, result.Frontmatter.Date);
        Assert.Equal(frontmatter.Tags, result.Frontmatter.Tags);
        Assert.Equal(frontmatter.Excerpt, result.Frontmatter.Excerpt);
        Assert.Contains("Body content here.", result.Body);
    }

    [Fact]
    public void Format_WithoutExcerpt_OmitsExcerptLine()
    {
        var frontmatter = new PostFrontmatter("No Excerpt", new DateOnly(2026, 1, 1), [], null);
        var formatted = FrontmatterParser.Format(frontmatter, "Body.");

        Assert.DoesNotContain("excerpt:", formatted);
    }
}
