using Portfolio.Domain.Dtos;

namespace Portfolio.Api.Services;

public interface IPortfolioService
{
    Task<IReadOnlyList<ProjectDto>> GetProjectsAsync();
    Task<IReadOnlyList<PostSummaryDto>> GetPostsAsync();
    Task<PostDetailDto?> GetPostBySlugAsync(string slug);
    Task<CommentDto?> AddCommentAsync(string slug, CreateCommentRequest request);
    Task<int?> ToggleLikeAsync(string slug, bool liked);
    Task<ResumeDto> GetResumeAsync();
}
