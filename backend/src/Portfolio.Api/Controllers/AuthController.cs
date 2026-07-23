using System.Security.Claims;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Options;
using Portfolio.Api.Auth;
using Portfolio.Api.GitHub;

namespace Portfolio.Api.Controllers;

[ApiController]
[Route("api/auth")]
public class AuthController(IOptions<GitHubOptions> gitHubOptions) : ControllerBase
{
    private readonly GitHubOptions _gitHubOptions = gitHubOptions.Value;

    /// <summary>
    /// Starts the GitHub OAuth handshake. Anyone can complete it (that's how
    /// OAuth works), but only the configured site owner's login satisfies
    /// the SiteOwner policy that gates admin write endpoints.
    /// </summary>
    [HttpGet("github/login")]
    public IActionResult Login([FromQuery] string? returnUrl)
    {
        var redirectUri = string.IsNullOrWhiteSpace(returnUrl) ? "/admin" : returnUrl;
        return Challenge(new AuthenticationProperties { RedirectUri = redirectUri }, AuthConstants.GitHubScheme);
    }

    [HttpGet("me")]
    public IActionResult Me()
    {
        var login = User.FindFirstValue(AuthConstants.GitHubLoginClaimType);
        var isOwner = User.Identity?.IsAuthenticated == true
                      && string.Equals(login, _gitHubOptions.Username, StringComparison.Ordinal);

        return Ok(new
        {
            authenticated = isOwner,
            login = isOwner ? login : null,
            avatarUrl = isOwner ? User.FindFirstValue(AuthConstants.GitHubAvatarClaimType) : null,
        });
    }

    [HttpPost("logout")]
    public async Task<IActionResult> Logout()
    {
        await HttpContext.SignOutAsync(AuthConstants.CookieScheme);
        return Ok();
    }
}
