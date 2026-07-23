using Microsoft.EntityFrameworkCore;
using Portfolio.Api.Data;
using Portfolio.Api.GitHub;
using Portfolio.Api.Services;
using Portfolio.Domain.Dtos;
using Portfolio.Domain.Entities;

namespace Portfolio.Api.Tests;

public class PortfolioServiceTests
{
    private static PortfolioDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<PortfolioDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        return new PortfolioDbContext(options);
    }

    private static PortfolioService CreateService(
        PortfolioDbContext db,
        FakeGitHubProjectsService? projects = null,
        FakeGitHubBlogService? blog = null) =>
        new(db, projects ?? new FakeGitHubProjectsService(), blog ?? new FakeGitHubBlogService());

    [Fact]
    public async Task GetProjectsAsync_DelegatesToGitHubProjectsService()
    {
        await using var db = CreateContext();
        var projects = new FakeGitHubProjectsService();
        var service = CreateService(db, projects: projects);

        var result = await service.GetProjectsAsync();

        Assert.Equal(FakeGitHubProjectsService.DefaultProjects, result);
    }

    [Fact]
    public async Task GetPostsAsync_MapsBlogContentFromGitHub()
    {
        await using var db = CreateContext();
        var service = CreateService(db);

        var posts = await service.GetPostsAsync();

        var post = Assert.Single(posts);
        Assert.Equal("rust-game-engine", post.Slug);
        Assert.Equal("Why I'm writing a game engine in Rust", post.Title);
        Assert.Equal("GAMEDEV", post.Tag);
        Assert.Equal(new DateOnly(2026, 6, 14), post.Date);
    }

    [Fact]
    public async Task GetPostsAsync_NewestFirst()
    {
        await using var db = CreateContext();
        var blog = new FakeGitHubBlogService([
            NewBlogPost("older", new DateOnly(2025, 1, 1)),
            NewBlogPost("newer", new DateOnly(2026, 1, 1)),
        ]);
        var service = CreateService(db, blog: blog);

        var posts = await service.GetPostsAsync();

        Assert.Equal(["newer", "older"], posts.Select(p => p.Slug));
    }

    [Fact]
    public async Task GetPostBySlugAsync_UnknownSlug_ReturnsNull()
    {
        await using var db = CreateContext();
        var service = CreateService(db);

        var post = await service.GetPostBySlugAsync("does-not-exist");

        Assert.Null(post);
    }

    [Fact]
    public async Task GetPostBySlugAsync_KnownSlug_ReturnsGitHubContentWithZeroEngagementByDefault()
    {
        await using var db = CreateContext();
        var service = CreateService(db);

        var result = await service.GetPostBySlugAsync("rust-game-engine");

        Assert.NotNull(result);
        Assert.Equal(0, result!.LikeCount);
        Assert.Empty(result.Comments);
        Assert.Contains("Flux Engine", result.Content);
    }

    [Fact]
    public async Task GetPostBySlugAsync_IncludesExistingComments()
    {
        await using var db = CreateContext();
        var engagement = new Post { Slug = "rust-game-engine" };
        engagement.Comments.Add(new Comment
        {
            Author = "@reader",
            Body = "nice post",
            CreatedAt = new DateOnly(2026, 1, 2),
            IsAuthor = false,
        });
        db.Posts.Add(engagement);
        await db.SaveChangesAsync();

        var service = CreateService(db);
        var result = await service.GetPostBySlugAsync("rust-game-engine");

        Assert.NotNull(result);
        Assert.Single(result!.Comments);
        Assert.Equal("@reader", result.Comments[0].Author);
    }

    [Fact]
    public async Task AddCommentAsync_KnownSlug_CreatesEngagementRowAndPersistsComment()
    {
        await using var db = CreateContext();
        var service = CreateService(db);

        var comment = await service.AddCommentAsync("rust-game-engine", new CreateCommentRequest("@tester", "Great read!"));

        Assert.NotNull(comment);
        Assert.Equal("@tester", comment!.Author);

        var post = await service.GetPostBySlugAsync("rust-game-engine");
        Assert.Contains(post!.Comments, c => c.Author == "@tester");
    }

    [Fact]
    public async Task AddCommentAsync_UnknownSlug_ReturnsNull()
    {
        await using var db = CreateContext();
        var service = CreateService(db);

        var comment = await service.AddCommentAsync("does-not-exist", new CreateCommentRequest("@tester", "Great read!"));

        Assert.Null(comment);
    }

    [Fact]
    public async Task ToggleLikeAsync_Liked_CreatesEngagementRowAndIncrementsCount()
    {
        await using var db = CreateContext();
        var service = CreateService(db);

        var after = await service.ToggleLikeAsync("rust-game-engine", liked: true);

        Assert.Equal(1, after);
        Assert.Single(db.Posts);
    }

    [Fact]
    public async Task ToggleLikeAsync_Unliked_NeverGoesNegative()
    {
        await using var db = CreateContext();
        var service = CreateService(db);

        var after = await service.ToggleLikeAsync("rust-game-engine", liked: false);

        Assert.Equal(0, after);
    }

    [Fact]
    public async Task ToggleLikeAsync_UnknownSlug_ReturnsNull()
    {
        await using var db = CreateContext();
        var service = CreateService(db);

        var after = await service.ToggleLikeAsync("does-not-exist", liked: true);

        Assert.Null(after);
    }

    [Fact]
    public async Task GetResumeAsync_StartsEmptyUntilContentIsAdded()
    {
        await using var db = CreateContext();
        var service = CreateService(db);

        var resume = await service.GetResumeAsync();

        Assert.Empty(resume.Experience);
        Assert.Empty(resume.Education);
        Assert.Empty(resume.Skills);
    }

    [Fact]
    public async Task GetResumeAsync_ReturnsSeededExperienceEducationAndSkills()
    {
        await using var db = CreateContext();
        db.ExperienceEntries.Add(new ExperienceEntry
        {
            Title = "Engineer",
            Organization = "ACME",
            Period = "2025 — NOW",
            Bullets = ["Did things"],
        });
        db.EducationEntries.Add(new EducationEntry { Degree = "BSc", Institution = "Uni", Status = "COMPLETED" });
        db.SkillGroups.Add(new SkillGroup { Name = "LANGUAGES", Skills = ["C#", "Rust"] });
        await db.SaveChangesAsync();

        var service = CreateService(db);
        var resume = await service.GetResumeAsync();

        Assert.Single(resume.Experience);
        Assert.Single(resume.Education);
        Assert.Single(resume.Skills);
        Assert.Contains("C#", resume.Skills[0].Skills);
    }

    private static BlogPostFile NewBlogPost(string slug, DateOnly date) => new(
        slug,
        new PostFrontmatter($"Title for {slug}", date, ["tag"], null),
        "Body text here.",
        "<p>Body text here.</p>",
        "sha");
}
