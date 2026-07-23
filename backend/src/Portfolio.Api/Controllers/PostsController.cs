using Microsoft.AspNetCore.Mvc;
using Portfolio.Api.Services;
using Portfolio.Domain.Dtos;

namespace Portfolio.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PostsController(IPortfolioService portfolioService) : ControllerBase
{
    [HttpGet]
    public async Task<IActionResult> GetPosts()
    {
        var posts = await portfolioService.GetPostsAsync();
        return Ok(posts);
    }

    [HttpGet("{slug}")]
    public async Task<IActionResult> GetPost(string slug)
    {
        var post = await portfolioService.GetPostBySlugAsync(slug);
        return post is null ? NotFound() : Ok(post);
    }

    [HttpPost("{slug}/comments")]
    public async Task<IActionResult> AddComment(string slug, [FromBody] CreateCommentRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Author) || string.IsNullOrWhiteSpace(request.Body))
        {
            return BadRequest("Author and body are required.");
        }

        var comment = await portfolioService.AddCommentAsync(slug, request);
        return comment is null ? NotFound() : Ok(comment);
    }

    [HttpPost("{slug}/like")]
    public async Task<IActionResult> ToggleLike(string slug, [FromBody] ToggleLikeRequest request)
    {
        var likeCount = await portfolioService.ToggleLikeAsync(slug, request.Liked);
        return likeCount is null ? NotFound() : Ok(new { likeCount });
    }
}

public record ToggleLikeRequest(bool Liked);
