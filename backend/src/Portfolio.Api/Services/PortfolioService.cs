using Microsoft.EntityFrameworkCore;
using Portfolio.Api.Data;
using Portfolio.Api.GitHub;
using Portfolio.Domain.Dtos;
using Portfolio.Domain.Entities;

namespace Portfolio.Api.Services;

public class PortfolioService(
    PortfolioDbContext db,
    IGitHubProjectsService gitHubProjects,
    IGitHubBlogService gitHubBlog) : IPortfolioService
{
    private const int WordsPerMinute = 200;

    public Task<IReadOnlyList<ProjectDto>> GetProjectsAsync() => gitHubProjects.GetProjectsAsync();

    public async Task<IReadOnlyList<PostSummaryDto>> GetPostsAsync()
    {
        var posts = await gitHubBlog.ListPostsAsync();
        return posts.Select(ToSummaryDto).ToList();
    }

    public async Task<PostDetailDto?> GetPostBySlugAsync(string slug)
    {
        var content = await gitHubBlog.GetPostAsync(slug);
        if (content is null)
        {
            return null;
        }

        var engagement = await db.Posts
            .Include(p => p.Comments)
            .FirstOrDefaultAsync(p => p.Slug == slug);

        return ToDetailDto(content, engagement);
    }

    public async Task<CommentDto?> AddCommentAsync(string slug, CreateCommentRequest request)
    {
        if (await gitHubBlog.GetPostAsync(slug) is null)
        {
            return null;
        }

        var engagement = await GetOrCreateEngagementAsync(slug);
        var comment = new Comment
        {
            PostId = engagement.Id,
            Author = request.Author,
            Body = request.Body,
            CreatedAt = DateOnly.FromDateTime(DateTime.UtcNow),
            LikeCount = 0,
            IsAuthor = false
        };

        db.Comments.Add(comment);
        await db.SaveChangesAsync();

        return ToCommentDto(comment);
    }

    public async Task<int?> ToggleLikeAsync(string slug, bool liked)
    {
        if (await gitHubBlog.GetPostAsync(slug) is null)
        {
            return null;
        }

        var engagement = await GetOrCreateEngagementAsync(slug);
        engagement.LikeCount = Math.Max(0, engagement.LikeCount + (liked ? 1 : -1));
        await db.SaveChangesAsync();
        return engagement.LikeCount;
    }

    public async Task<ResumeDto> GetResumeAsync()
    {
        var experience = await db.ExperienceEntries
            .OrderBy(e => e.SortOrder)
            .Select(e => new ExperienceEntryDto(e.Title, e.Organization, e.Period, e.Bullets))
            .ToListAsync();

        var education = await db.EducationEntries
            .OrderBy(e => e.SortOrder)
            .Select(e => new EducationEntryDto(e.Degree, e.Institution, e.Status))
            .ToListAsync();

        var skills = await db.SkillGroups
            .OrderBy(s => s.SortOrder)
            .Select(s => new SkillGroupDto(s.Name, s.Skills))
            .ToListAsync();

        return new ResumeDto(experience, education, skills);
    }

    private async Task<Post> GetOrCreateEngagementAsync(string slug)
    {
        var engagement = await db.Posts.FirstOrDefaultAsync(p => p.Slug == slug);
        if (engagement is not null)
        {
            return engagement;
        }

        engagement = new Post { Slug = slug, LikeCount = 0 };
        db.Posts.Add(engagement);
        await db.SaveChangesAsync();
        return engagement;
    }

    private static PostSummaryDto ToSummaryDto(BlogPostFile post) => new(
        post.Slug,
        post.Frontmatter.Title,
        ExcerptOf(post),
        PrimaryTag(post.Frontmatter.Tags),
        post.Frontmatter.Date,
        ReadMinutesOf(post.Body));

    private static PostDetailDto ToDetailDto(BlogPostFile post, Post? engagement) => new(
        post.Slug,
        post.Frontmatter.Title,
        post.Html,
        PrimaryTag(post.Frontmatter.Tags),
        post.Frontmatter.Date,
        ReadMinutesOf(post.Body),
        engagement?.LikeCount ?? 0,
        engagement?.Comments.OrderBy(c => c.Id).Select(ToCommentDto).ToList() ?? []);

    private static CommentDto ToCommentDto(Comment c) =>
        new(c.Id, c.Author, c.Body, c.CreatedAt, c.LikeCount, c.IsAuthor, c.ParentCommentId);

    private static string PrimaryTag(IReadOnlyList<string> tags) =>
        tags.Count > 0 ? tags[0].ToUpperInvariant() : "POST";

    private static string ExcerptOf(BlogPostFile post)
    {
        if (!string.IsNullOrWhiteSpace(post.Frontmatter.Excerpt))
        {
            return post.Frontmatter.Excerpt;
        }

        var plainText = System.Text.RegularExpressions.Regex.Replace(post.Body, "<[^>]+>|[#*`_>-]", " ").Trim();
        var collapsed = System.Text.RegularExpressions.Regex.Replace(plainText, @"\s+", " ");
        return collapsed.Length > 160 ? collapsed[..160].TrimEnd() + "…" : collapsed;
    }

    private static int ReadMinutesOf(string body)
    {
        var wordCount = body.Split([' ', '\n', '\t', '\r'], StringSplitOptions.RemoveEmptyEntries).Length;
        return Math.Max(1, (int)Math.Round(wordCount / (double)WordsPerMinute));
    }
}
