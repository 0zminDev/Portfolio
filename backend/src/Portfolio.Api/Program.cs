using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authentication.OAuth;
using Microsoft.AspNetCore.HttpOverrides;
using Microsoft.EntityFrameworkCore;
using Portfolio.Api.Auth;
using Portfolio.Api.Data;
using Portfolio.Api.GitHub;
using Portfolio.Api.Services;

var builder = WebApplication.CreateBuilder(args);

const string CorsPolicy = "Frontend";

builder.Services.AddControllers();
builder.Services.AddOpenApi();

builder.Services.AddDbContext<PortfolioDbContext>(options =>
    options.UseSqlite(builder.Configuration.GetConnectionString("Portfolio") ?? "Data Source=portfolio.db"));

builder.Services.AddScoped<IPortfolioService, PortfolioService>();

builder.Services.Configure<GitHubOptions>(options =>
{
    builder.Configuration.GetSection(GitHubOptions.SectionName).Bind(options);
    // Conventional plain env var fallback, alongside the GitHub:Token / GitHub__Token config key.
    options.Token ??= Environment.GetEnvironmentVariable("GITHUB_TOKEN");
});

builder.Services.AddMemoryCache();

void ConfigureGitHubClient(HttpClient client)
{
    client.BaseAddress = new Uri("https://api.github.com/");
    client.DefaultRequestHeaders.Add("Accept", "application/vnd.github+json");
    client.DefaultRequestHeaders.Add("User-Agent", "0zmindev-portfolio");
    client.DefaultRequestHeaders.Add("X-GitHub-Api-Version", "2022-11-28");
}

builder.Services.AddHttpClient<IGitHubProjectsService, GitHubProjectsService>(ConfigureGitHubClient);
builder.Services.AddHttpClient<IGitHubBlogService, GitHubBlogService>(ConfigureGitHubClient);

// GitHub OAuth "login" gates the admin panel: anyone can complete the OAuth
// handshake (that's how OAuth works), but only the account matching
// GitHub:Username satisfies the SiteOwner policy used on write endpoints.
var siteOwnerLogin = builder.Configuration["GitHub:Username"] ?? "0zminDev";
var oauthClientId = builder.Configuration["GitHubOAuth:ClientId"]
                     ?? Environment.GetEnvironmentVariable("GITHUB_OAUTH_CLIENT_ID");
var oauthClientSecret = builder.Configuration["GitHubOAuth:ClientSecret"]
                         ?? Environment.GetEnvironmentVariable("GITHUB_OAUTH_CLIENT_SECRET");
var oauthConfigured = !string.IsNullOrWhiteSpace(oauthClientId) && !string.IsNullOrWhiteSpace(oauthClientSecret);

builder.Services
    .AddAuthentication(options =>
    {
        // Cookie is the default for authenticate/sign-in/challenge, so an
        // [Authorize] failure returns a clean 401/403 (via the events below)
        // instead of redirecting to GitHub. Only AuthController.Login()
        // explicitly challenges the GitHub scheme to start a login.
        options.DefaultScheme = AuthConstants.CookieScheme;
        options.DefaultSignInScheme = AuthConstants.CookieScheme;
        options.DefaultChallengeScheme = AuthConstants.CookieScheme;
    })
    .AddCookie(AuthConstants.CookieScheme, options =>
    {
        options.Cookie.Name = "portfolio_admin";
        options.Cookie.HttpOnly = true;
        options.Cookie.SameSite = SameSiteMode.Lax;
        options.ExpireTimeSpan = TimeSpan.FromDays(7);
        options.SlidingExpiration = true;
        // This is an API, not an MVC app — return status codes instead of HTML redirects.
        options.Events.OnRedirectToLogin = ctx =>
        {
            ctx.Response.StatusCode = StatusCodes.Status401Unauthorized;
            return Task.CompletedTask;
        };
        options.Events.OnRedirectToAccessDenied = ctx =>
        {
            ctx.Response.StatusCode = StatusCodes.Status403Forbidden;
            return Task.CompletedTask;
        };
    })
    .AddOAuth(AuthConstants.GitHubScheme, options =>
    {
        // Placeholder values when unconfigured, so the app still starts and serves
        // public content — only the login flow itself would fail until real
        // credentials are provided (see the startup warning below).
        options.ClientId = oauthClientId ?? "not-configured";
        options.ClientSecret = oauthClientSecret ?? "not-configured";
        options.CallbackPath = "/api/auth/github/callback";
        options.AuthorizationEndpoint = "https://github.com/login/oauth/authorize";
        options.TokenEndpoint = "https://github.com/login/oauth/access_token";
        options.UserInformationEndpoint = "https://api.github.com/user";
        // public_repo lets the signed-in owner publish to the (public) blog repo
        // using their own token — no separate write-scoped PAT is needed.
        options.Scope.Add("public_repo");
        options.Scope.Add("read:user");
        options.SaveTokens = true;

        options.ClaimActions.MapJsonKey(AuthConstants.GitHubLoginClaimType, "login");
        options.ClaimActions.MapJsonKey(AuthConstants.GitHubAvatarClaimType, "avatar_url");

        options.Events = new OAuthEvents
        {
            OnCreatingTicket = async context =>
            {
                using var request = new HttpRequestMessage(HttpMethod.Get, context.Options.UserInformationEndpoint);
                request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", context.AccessToken);
                request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

                using var response = await context.Backchannel.SendAsync(
                    request, HttpCompletionOption.ResponseHeadersRead, context.HttpContext.RequestAborted);
                response.EnsureSuccessStatusCode();

                using var user = JsonDocument.Parse(await response.Content.ReadAsStringAsync(context.HttpContext.RequestAborted));
                context.RunClaimActions(user.RootElement);
            },
        };
    });

builder.Services.AddAuthorizationBuilder()
    .AddPolicy(AuthConstants.SiteOwnerPolicy, policy => policy.RequireClaim(AuthConstants.GitHubLoginClaimType, siteOwnerLogin));

// Trusts X-Forwarded-Host/-Proto from the Express SSR server that proxies
// /api, so the OAuth handler builds redirect_uri against the public-facing
// frontend address instead of this (often internal-only) backend address.
// KnownNetworks/KnownProxies are cleared because the proxy's IP isn't fixed
// across environments (dev, docker-compose, etc.) — acceptable because this
// backend is meant to sit behind that proxy, not be reachable directly by
// untrusted clients in production.
builder.Services.Configure<ForwardedHeadersOptions>(options =>
{
    options.ForwardedHeaders = ForwardedHeaders.XForwardedFor | ForwardedHeaders.XForwardedProto | ForwardedHeaders.XForwardedHost;
    options.KnownIPNetworks.Clear();
    options.KnownProxies.Clear();
});

builder.Services.AddCors(options =>
{
    options.AddPolicy(CorsPolicy, policy =>
    {
        var origins = builder.Configuration.GetSection("Cors:AllowedOrigins").Get<string[]>()
                      ?? ["http://localhost:4200"];
        policy.WithOrigins(origins).AllowAnyHeader().AllowAnyMethod();
    });
});

var app = builder.Build();

using (var scope = app.Services.CreateScope())
{
    var db = scope.ServiceProvider.GetRequiredService<PortfolioDbContext>();
    db.Database.EnsureCreated();
}

if (!oauthConfigured)
{
    app.Logger.LogWarning(
        "GitHub OAuth is not configured (GitHubOAuth:ClientId/ClientSecret or " +
        "GITHUB_OAUTH_CLIENT_ID/GITHUB_OAUTH_CLIENT_SECRET) — admin login will not work until it is.");
}

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseForwardedHeaders();
app.UseCors(CorsPolicy);
app.UseHttpsRedirection();
app.UseAuthentication();
app.UseAuthorization();
app.MapControllers();

app.Run();

public partial class Program;
