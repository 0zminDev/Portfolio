using Microsoft.EntityFrameworkCore;
using Portfolio.Api.Data;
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

    private static PortfolioService CreateService(PortfolioDbContext db, FakeGitHubProjectsService? gitHub = null) =>
        new(db, gitHub ?? new FakeGitHubProjectsService());

    [Fact]
    public async Task GetProjectsAsync_DelegatesToGitHubProjectsService()
    {
        await using var db = CreateContext();
        var gitHub = new FakeGitHubProjectsService();
        var service = CreateService(db, gitHub);

        var projects = await service.GetProjectsAsync();

        Assert.Equal(FakeGitHubProjectsService.DefaultProjects, projects);
    }

    [Fact]
    public async Task GetPostsAsync_ReturnsPostsNewestFirst()
    {
        await using var db = CreateContext();
        db.Posts.AddRange(
            NewPost("older", date: new DateOnly(2025, 1, 1)),
            NewPost("newer", date: new DateOnly(2026, 1, 1)));
        await db.SaveChangesAsync();

        var service = CreateService(db);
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
    public async Task GetPostBySlugAsync_KnownSlug_IncludesComments()
    {
        await using var db = CreateContext();
        var post = NewPost("hello-world");
        post.Comments.Add(new Comment
        {
            Author = "@reader",
            Body = "nice post",
            CreatedAt = new DateOnly(2026, 1, 2),
            IsAuthor = false,
        });
        db.Posts.Add(post);
        await db.SaveChangesAsync();

        var service = CreateService(db);
        var result = await service.GetPostBySlugAsync("hello-world");

        Assert.NotNull(result);
        Assert.Single(result!.Comments);
        Assert.Equal("@reader", result.Comments[0].Author);
    }

    [Fact]
    public async Task AddCommentAsync_KnownSlug_PersistsComment()
    {
        await using var db = CreateContext();
        db.Posts.Add(NewPost("hello-world"));
        await db.SaveChangesAsync();

        var service = CreateService(db);
        var comment = await service.AddCommentAsync("hello-world", new CreateCommentRequest("@tester", "Great read!"));

        Assert.NotNull(comment);
        Assert.Equal("@tester", comment!.Author);

        var post = await service.GetPostBySlugAsync("hello-world");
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
    public async Task ToggleLikeAsync_Liked_IncrementsCount()
    {
        await using var db = CreateContext();
        db.Posts.Add(NewPost("hello-world", likeCount: 5));
        await db.SaveChangesAsync();

        var service = CreateService(db);
        var after = await service.ToggleLikeAsync("hello-world", liked: true);

        Assert.Equal(6, after);
    }

    [Fact]
    public async Task ToggleLikeAsync_Unliked_DecrementsCountButNeverGoesNegative()
    {
        await using var db = CreateContext();
        db.Posts.Add(NewPost("hello-world", likeCount: 0));
        await db.SaveChangesAsync();

        var service = CreateService(db);
        var after = await service.ToggleLikeAsync("hello-world", liked: false);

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

    private static Post NewPost(string slug, DateOnly? date = null, int likeCount = 0) => new()
    {
        Slug = slug,
        Title = $"Title for {slug}",
        Excerpt = "excerpt",
        Content = "<p>content</p>",
        Tag = "TAG",
        Date = date ?? new DateOnly(2026, 1, 1),
        ReadMinutes = 5,
        LikeCount = likeCount,
    };
}
