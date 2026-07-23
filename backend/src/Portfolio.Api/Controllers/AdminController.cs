using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Portfolio.Api.Auth;
using Portfolio.Api.GitHub;
using Portfolio.Domain.Dtos;

namespace Portfolio.Api.Controllers;

/// <summary>
/// Blog admin endpoints — gated to the site owner's own GitHub account.
/// Publishing commits directly to the blog repo using the signed-in
/// owner's OAuth access token (requested with the `public_repo` scope),
/// not a separately configured service token.
/// </summary>
[ApiController]
[Route("api/admin")]
[Authorize(Policy = AuthConstants.SiteOwnerPolicy)]
public class AdminController(IGitHubBlogService blog) : ControllerBase
{
    [HttpGet("posts")]
    public async Task<IActionResult> GetPosts()
    {
        var posts = await blog.ListPostsAsync();
        return Ok(posts.Select(ToAdminPostDto));
    }

    [HttpPut("posts/{slug}")]
    public async Task<IActionResult> PublishPost(string slug, [FromBody] PublishPostRequest request)
    {
        if (string.IsNullOrWhiteSpace(request.Title) || string.IsNullOrWhiteSpace(request.Body))
        {
            return BadRequest("Title and body are required.");
        }

        var accessToken = await HttpContext.GetTokenAsync("access_token");
        if (string.IsNullOrEmpty(accessToken))
        {
            return Unauthorized("No GitHub access token on this session — please sign in again.");
        }

        var frontmatter = new PostFrontmatter(request.Title, request.Date, request.Tags ?? [], request.Excerpt);
        var result = await blog.PublishPostAsync(accessToken, slug, frontmatter, request.Body);

        if (!result.Success)
        {
            return Problem(detail: result.ErrorMessage, statusCode: StatusCodes.Status502BadGateway);
        }

        return Ok(ToAdminPostDto(result.Post!));
    }

    private static AdminPostDto ToAdminPostDto(BlogPostFile post) => new(
        post.Slug,
        post.Frontmatter.Title,
        post.Frontmatter.Date,
        post.Frontmatter.Tags,
        post.Frontmatter.Excerpt,
        post.Body);
}
