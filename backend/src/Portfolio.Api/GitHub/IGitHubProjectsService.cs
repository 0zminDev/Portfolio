using Portfolio.Domain.Dtos;

namespace Portfolio.Api.GitHub;

public interface IGitHubProjectsService
{
    Task<IReadOnlyList<ProjectDto>> GetProjectsAsync(CancellationToken cancellationToken = default);
}
