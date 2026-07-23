using Microsoft.EntityFrameworkCore;
using Portfolio.Api.Data;
using Portfolio.Api.Services;
using Portfolio.Domain.Dtos;

namespace Portfolio.Api.Tests;

public class PortfolioServiceTests
{
    private static PortfolioDbContext CreateSeededContext()
    {
        var options = new DbContextOptionsBuilder<PortfolioDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options;

        var db = new PortfolioDbContext(options);
        DbSeeder.Seed(db);
        return db;
    }

    [Fact]
    public async Task GetProjectsAsync_ReturnsProjectsInSortOrder()
    {
        await using var db = CreateSeededContext();
        var service = new PortfolioService(db);

        var projects = await service.GetProjectsAsync();

        Assert.NotEmpty(projects);
        Assert.Equal("FLUX_ENGINE", projects[0].Name);
        Assert.Equal("AROUNDU", projects[1].Name);
    }

    [Fact]
    public async Task GetPostsAsync_ReturnsPostsNewestFirst()
    {
        await using var db = CreateSeededContext();
        var service = new PortfolioService(db);

        var posts = await service.GetPostsAsync();

        Assert.True(posts.Count >= 2);
        Assert.True(posts[0].Date >= posts[1].Date);
    }

    [Fact]
    public async Task GetPostBySlugAsync_UnknownSlug_ReturnsNull()
    {
        await using var db = CreateSeededContext();
        var service = new PortfolioService(db);

        var post = await service.GetPostBySlugAsync("does-not-exist");

        Assert.Null(post);
    }

    [Fact]
    public async Task GetPostBySlugAsync_KnownSlug_IncludesComments()
    {
        await using var db = CreateSeededContext();
        var service = new PortfolioService(db);

        var post = await service.GetPostBySlugAsync("rust-game-engine");

        Assert.NotNull(post);
        Assert.NotEmpty(post!.Comments);
        Assert.Contains(post.Comments, c => c.IsAuthor);
    }

    [Fact]
    public async Task AddCommentAsync_KnownSlug_PersistsComment()
    {
        await using var db = CreateSeededContext();
        var service = new PortfolioService(db);

        var comment = await service.AddCommentAsync(
            "rust-game-engine",
            new CreateCommentRequest("@tester", "Great read!"));

        Assert.NotNull(comment);
        Assert.Equal("@tester", comment!.Author);

        var post = await service.GetPostBySlugAsync("rust-game-engine");
        Assert.Contains(post!.Comments, c => c.Author == "@tester");
    }

    [Fact]
    public async Task AddCommentAsync_UnknownSlug_ReturnsNull()
    {
        await using var db = CreateSeededContext();
        var service = new PortfolioService(db);

        var comment = await service.AddCommentAsync(
            "does-not-exist",
            new CreateCommentRequest("@tester", "Great read!"));

        Assert.Null(comment);
    }

    [Fact]
    public async Task ToggleLikeAsync_Liked_IncrementsCount()
    {
        await using var db = CreateSeededContext();
        var service = new PortfolioService(db);

        var before = (await service.GetPostBySlugAsync("rust-game-engine"))!.LikeCount;
        var after = await service.ToggleLikeAsync("rust-game-engine", liked: true);

        Assert.Equal(before + 1, after);
    }

    [Fact]
    public async Task ToggleLikeAsync_Unliked_DecrementsCountButNeverGoesNegative()
    {
        await using var db = CreateSeededContext();
        var service = new PortfolioService(db);

        var post = await db.Posts.FirstAsync(p => p.Slug == "vulkan-sync-for-csharp-devs");
        post.LikeCount = 0;
        await db.SaveChangesAsync();

        var after = await service.ToggleLikeAsync("vulkan-sync-for-csharp-devs", liked: false);

        Assert.Equal(0, after);
    }

    [Fact]
    public async Task GetResumeAsync_ReturnsExperienceEducationAndSkills()
    {
        await using var db = CreateSeededContext();
        var service = new PortfolioService(db);

        var resume = await service.GetResumeAsync();

        Assert.NotEmpty(resume.Experience);
        Assert.NotEmpty(resume.Education);
        Assert.NotEmpty(resume.Skills);
        Assert.Contains(resume.Skills, s => s.Name == "LANGUAGES" && s.Skills.Contains("C#"));
    }
}
