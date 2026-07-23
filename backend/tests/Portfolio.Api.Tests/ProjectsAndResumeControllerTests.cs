using System.Net.Http.Json;
using Portfolio.Domain.Dtos;

namespace Portfolio.Api.Tests;

public class ProjectsAndResumeControllerTests(PortfolioApiFactory factory) : IClassFixture<PortfolioApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task GetProjects_ReturnsSeededProjects()
    {
        var response = await _client.GetAsync("/api/projects");

        response.EnsureSuccessStatusCode();
        var projects = await response.Content.ReadFromJsonAsync<List<ProjectDto>>();
        Assert.NotNull(projects);
        Assert.Contains(projects!, p => p.Slug == "flux-engine");
        Assert.Contains(projects!, p => p.Slug == "aroundu");
    }

    [Fact]
    public async Task GetResume_ReturnsExperienceEducationAndSkills()
    {
        var response = await _client.GetAsync("/api/resume");

        response.EnsureSuccessStatusCode();
        var resume = await response.Content.ReadFromJsonAsync<ResumeDto>();
        Assert.NotNull(resume);
        Assert.NotEmpty(resume!.Experience);
        Assert.NotEmpty(resume.Education);
        Assert.NotEmpty(resume.Skills);
    }
}
