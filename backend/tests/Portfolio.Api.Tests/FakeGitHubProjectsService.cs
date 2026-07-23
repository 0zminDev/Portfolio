using Portfolio.Api.GitHub;
using Portfolio.Domain.Dtos;

namespace Portfolio.Api.Tests;

/// <summary>Test double that avoids real network calls to the GitHub API.</summary>
public class FakeGitHubProjectsService(IReadOnlyList<ProjectDto>? projects = null) : IGitHubProjectsService
{
    public static readonly IReadOnlyList<ProjectDto> DefaultProjects =
    [
        new ProjectDto("liftoff", "LIFTOFF", "ASSEMBLY", "my own bootloader", "0zminDev/liftoff"),
        new ProjectDto("aroundu", "AROUNDU", "C#", "location-based social app", "0zminDev/Aroundu"),
    ];

    private readonly IReadOnlyList<ProjectDto> _projects = projects ?? DefaultProjects;

    public Task<IReadOnlyList<ProjectDto>> GetProjectsAsync(CancellationToken cancellationToken = default) =>
        Task.FromResult(_projects);
}
