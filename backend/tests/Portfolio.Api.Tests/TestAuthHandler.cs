using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Portfolio.Api.Auth;

namespace Portfolio.Api.Tests;

/// <summary>
/// Stand-in for the real cookie/OAuth pipeline in integration tests: reads a
/// GitHub login (and optionally an access token) from request headers
/// instead of an actual signed cookie, so tests can simulate "signed in as
/// the owner" / "signed in as someone else" / "not signed in" without a
/// live OAuth handshake.
/// </summary>
public class TestAuthHandler(IOptionsMonitor<AuthenticationSchemeOptions> options, ILoggerFactory logger, UrlEncoder encoder)
    : AuthenticationHandler<AuthenticationSchemeOptions>(options, logger, encoder)
{
    public const string SchemeName = "TestScheme";
    public const string LoginHeader = "X-Test-GitHub-Login";
    public const string TokenHeader = "X-Test-GitHub-Token";

    protected override Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (!Request.Headers.TryGetValue(LoginHeader, out var login) || string.IsNullOrWhiteSpace(login))
        {
            return Task.FromResult(AuthenticateResult.NoResult());
        }

        var claims = new[] { new Claim(AuthConstants.GitHubLoginClaimType, login.ToString()) };
        var identity = new ClaimsIdentity(claims, SchemeName);
        var principal = new ClaimsPrincipal(identity);
        var ticket = new AuthenticationTicket(principal, SchemeName);

        if (Request.Headers.TryGetValue(TokenHeader, out var token) && !string.IsNullOrWhiteSpace(token))
        {
            ticket.Properties.StoreTokens([new AuthenticationToken { Name = "access_token", Value = token.ToString() }]);
        }

        return Task.FromResult(AuthenticateResult.Success(ticket));
    }
}
