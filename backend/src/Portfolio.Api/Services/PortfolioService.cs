using Microsoft.EntityFrameworkCore;
using Portfolio.Api.Data;
using Portfolio.Domain.Dtos;
using Portfolio.Domain.Entities;

namespace Portfolio.Api.Services;

public class PortfolioService(PortfolioDbContext db) : IPortfolioService
{
    public async Task<IReadOnlyList<ProjectDto>> GetProjectsAsync()
    {
        return await db.Projects
            .OrderBy(p => p.SortOrder)
            .Select(p => new ProjectDto(p.Slug, p.Name, p.Category, p.Description, p.RepoPath))
            .ToListAsync();
    }

    public async Task<IReadOnlyList<PostSummaryDto>> GetPostsAsync()
    {
        return await db.Posts
            .OrderByDescending(p => p.Date)
            .Select(p => new PostSummaryDto(p.Slug, p.Title, p.Excerpt, p.Tag, p.Date, p.ReadMinutes))
            .ToListAsync();
    }

    public async Task<PostDetailDto?> GetPostBySlugAsync(string slug)
    {
        var post = await db.Posts
            .Include(p => p.Comments)
            .FirstOrDefaultAsync(p => p.Slug == slug);

        return post is null ? null : ToDetailDto(post);
    }

    public async Task<CommentDto?> AddCommentAsync(string slug, CreateCommentRequest request)
    {
        var post = await db.Posts.FirstOrDefaultAsync(p => p.Slug == slug);
        if (post is null)
        {
            return null;
        }

        var comment = new Comment
        {
            PostId = post.Id,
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
        var post = await db.Posts.FirstOrDefaultAsync(p => p.Slug == slug);
        if (post is null)
        {
            return null;
        }

        post.LikeCount = Math.Max(0, post.LikeCount + (liked ? 1 : -1));
        await db.SaveChangesAsync();
        return post.LikeCount;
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

    private static PostDetailDto ToDetailDto(Post post) => new(
        post.Slug,
        post.Title,
        post.Content,
        post.Tag,
        post.Date,
        post.ReadMinutes,
        post.LikeCount,
        post.Comments.OrderBy(c => c.Id).Select(ToCommentDto).ToList());

    private static CommentDto ToCommentDto(Comment c) =>
        new(c.Id, c.Author, c.Body, c.CreatedAt, c.LikeCount, c.IsAuthor, c.ParentCommentId);
}
