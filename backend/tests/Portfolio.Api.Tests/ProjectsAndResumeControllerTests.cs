using System.Net.Http.Json;
using Portfolio.Domain.Dtos;
using Portfolio.Domain.Entities;

namespace Portfolio.Api.Tests;

public class ProjectsAndResumeControllerTests(PortfolioApiFactory factory) : IClassFixture<PortfolioApiFactory>
{
    private readonly HttpClient _client = factory.CreateClient();

    [Fact]
    public async Task GetProjects_ReturnsProjectsFromGitHubService()
    {
        var response = await _client.GetAsync("/api/projects");

        response.EnsureSuccessStatusCode();
        var projects = await response.Content.ReadFromJsonAsync<List<ProjectDto>>();
        Assert.NotNull(projects);
        Assert.Equal(FakeGitHubProjectsService.DefaultProjects, projects);
    }

    [Fact]
    public async Task GetResume_ReturnsSeededContentWhenPresent()
    {
        await factory.SeedAsync(db =>
        {
            db.ExperienceEntries.Add(new ExperienceEntry
            {
                Title = "Resume Test Role",
                Organization = "Resume Test Org",
                Period = "2026 — NOW",
                Bullets = ["Bullet one"],
            });
        });

        var response = await _client.GetAsync("/api/resume");

        response.EnsureSuccessStatusCode();
        var resume = await response.Content.ReadFromJsonAsync<ResumeDto>();
        Assert.Contains(resume!.Experience, e => e.Title == "Resume Test Role");
    }
}
