using Microsoft.AspNetCore.Mvc;
using Portfolio.Api.Services;

namespace Portfolio.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class ResumeController(IPortfolioService portfolioService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetResume()
    {
        var resume = await portfolioService.GetResumeAsync();
        return Ok(resume);
    }
}
