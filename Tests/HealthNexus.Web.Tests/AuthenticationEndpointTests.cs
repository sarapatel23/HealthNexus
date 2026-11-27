using HealthNexus.ApplicationLayer.Auth.DTOs;
using HealthNexus.ApplicationLayer.Auth.Handlers;
using HealthNexus.Endpoints;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Components.Forms;
using HealthNexus.Auth;

namespace HealthNexus.Web.Tests;

public class AuthenticationEndpointTests
{
    [Theory]
    [InlineData("Admin")]
    [InlineData("Doctor")]
    [InlineData("Nurse")]
    public async Task LoginIssuesAuthenticatedRoleCookie_AndLogoutClearsIt(string role)
    {
        await using var app = await CreateTestApp(role, succeeded: true);
        var client = app.GetTestClient();

        var csrf = await GetAntiforgeryTokenAsync(client);
        using var loginResponse = await PostFormAsync(
            client,
            "/auth/login",
            csrf,
            [new KeyValuePair<string, string>("Email", "user@example.com"),
             new KeyValuePair<string, string>("Password", "password")]);

        Assert.Equal(StatusCodes.Status302Found, (int)loginResponse.StatusCode);
        Assert.Equal(
            role == "Nurse" ? "/nurse" : "/dashboard",
            loginResponse.Headers.Location?.OriginalString);
        var authCookie = GetCookie(loginResponse, ".HealthNexus.Auth");
        Assert.False(string.IsNullOrWhiteSpace(authCookie));

        client.DefaultRequestHeaders.Add("Cookie", authCookie);
        using var identityResponse = await client.GetAsync("/protected");
        Assert.Equal(role, await identityResponse.Content.ReadAsStringAsync());
        using var adminResponse = await client.GetAsync("/admin-only");
        using var doctorResponse = await client.GetAsync("/doctor-only");
        using var nurseResponse = await client.GetAsync("/nurse-only");
        Assert.Equal(
            role == "Admin" ? StatusCodes.Status200OK : StatusCodes.Status302Found,
            (int)adminResponse.StatusCode);
        Assert.Equal(
            role is "Admin" or "Doctor" ? StatusCodes.Status200OK : StatusCodes.Status302Found,
            (int)doctorResponse.StatusCode);
        Assert.Equal(
            role == "Nurse" ? StatusCodes.Status200OK : StatusCodes.Status302Found,
            (int)nurseResponse.StatusCode);
        if (role != "Admin")
        {
            Assert.Equal("/login?error=forbidden", adminResponse.Headers.Location?.OriginalString);
        }
        if (role == "Nurse")
        {
            Assert.Equal("/login?error=forbidden", doctorResponse.Headers.Location?.OriginalString);
        }
        else
        {
            Assert.Equal("/login?error=forbidden", nurseResponse.Headers.Location?.OriginalString);
        }
        client.DefaultRequestHeaders.Remove("Cookie");

        var logoutCsrf = await GetAntiforgeryTokenAsync(client, authCookie);
        using var logoutResponse = await PostFormAsync(
            client,
            "/auth/logout",
            logoutCsrf,
            [],
            authCookie);

        Assert.Equal(StatusCodes.Status302Found, (int)logoutResponse.StatusCode);
        Assert.Equal("/login", logoutResponse.Headers.Location?.OriginalString);
        Assert.Contains(
            loginResponse.Headers.GetValues("Set-Cookie"),
            value => value.StartsWith(".HealthNexus.Auth=", StringComparison.Ordinal) &&
                     value.Contains("httponly", StringComparison.OrdinalIgnoreCase) &&
                     value.Contains("samesite=strict", StringComparison.OrdinalIgnoreCase));
        Assert.Contains(
            logoutResponse.Headers.GetValues("Set-Cookie"),
            value => value.Contains("expires=", StringComparison.OrdinalIgnoreCase));

        using var anonymousResponse = await client.GetAsync("/protected");
        Assert.Equal(StatusCodes.Status302Found, (int)anonymousResponse.StatusCode);
    }

    [Fact]
    public async Task LoginWithInvalidCredentials_DoesNotIssueAuthenticationCookie()
    {
        await using var app = await CreateTestApp("Admin", succeeded: false);
        var client = app.GetTestClient();
        var csrf = await GetAntiforgeryTokenAsync(client);

        using var response = await PostFormAsync(
            client,
            "/auth/login",
            csrf,
            [new KeyValuePair<string, string>("Email", "user@example.com"),
             new KeyValuePair<string, string>("Password", "wrong")]);

        Assert.Equal("/login?error=invalid", response.Headers.Location?.OriginalString);
        Assert.False(
            response.Headers.TryGetValues("Set-Cookie", out var setCookieHeaders) &&
            setCookieHeaders.Any(value => value.StartsWith(".HealthNexus.Auth=", StringComparison.Ordinal)));
    }

    [Fact]
    public async Task LoginWithoutAntiforgeryToken_IsRejected()
    {
        await using var app = await CreateTestApp("Admin", succeeded: true);
        var client = app.GetTestClient();

        using var response = await client.PostAsync(
            "/auth/login",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["Email"] = "user@example.com",
                ["Password"] = "password"
            }));

        Assert.Equal(StatusCodes.Status400BadRequest, (int)response.StatusCode);
    }

    private static async Task<WebApplication> CreateTestApp(string role, bool succeeded)
    {
        var builder = WebApplication.CreateBuilder();
        builder.WebHost.UseTestServer();
        builder.Services.AddAntiforgery();
        builder.Services.AddHttpContextAccessor();
        builder.Services.AddScoped<AntiforgeryStateProvider, HttpContextAntiforgeryStateProvider>();
        builder.Services.AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
            .AddCookie(options =>
            {
                options.Cookie.Name = ".HealthNexus.Auth";
                options.LoginPath = "/login";
                options.AccessDeniedPath = "/login";
                options.Cookie.HttpOnly = true;
                options.Cookie.IsEssential = true;
                options.Cookie.SameSite = SameSiteMode.Strict;
                options.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
                options.Events.OnRedirectToAccessDenied = context =>
                {
                    context.Response.Redirect("/login?error=forbidden");
                    return Task.CompletedTask;
                };
            });
        builder.Services.AddAuthorization();
        builder.Services.AddSingleton<ILoginCommandHandler>(
            new FakeLoginCommandHandler(role, succeeded));

        var app = builder.Build();
        app.UseAuthentication();
        app.UseAuthorization();
        app.UseAntiforgery();
        app.MapGet("/antiforgery", (AntiforgeryStateProvider stateProvider) =>
        {
            var token = stateProvider.GetAntiforgeryToken();
            return token is null
                ? Results.Problem("No antiforgery token was generated.")
                : Results.Text(token.Value);
        }).AllowAnonymous();
        app.MapAuthenticationEndpoints();
        app.MapGet("/protected", (HttpContext context) =>
            context.User.FindFirst(System.Security.Claims.ClaimTypes.Role)?.Value ?? "missing")
            .RequireAuthorization();
        app.MapGet("/admin-only", () => Results.Ok())
            .RequireAuthorization(policy => policy.RequireRole("Admin"));
        app.MapGet("/doctor-only", () => Results.Ok())
            .RequireAuthorization(policy => policy.RequireRole("Admin", "Doctor"));
        app.MapGet("/nurse-only", () => Results.Ok())
            .RequireAuthorization(policy => policy.RequireRole("Nurse"));
        await app.StartAsync();
        return app;
    }

    private static async Task<(string RequestToken, string AntiforgeryCookie)> GetAntiforgeryTokenAsync(
        HttpClient client,
        string? existingCookie = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, "/antiforgery");
        if (!string.IsNullOrEmpty(existingCookie))
        {
            request.Headers.Add("Cookie", existingCookie);
        }

        using var response = await client.SendAsync(request);
        response.EnsureSuccessStatusCode();
        var requestToken = await response.Content.ReadAsStringAsync();
        var antiforgeryCookie = response.Headers.GetValues("Set-Cookie")
            .First(value => value.StartsWith(".AspNetCore.Antiforgery.", StringComparison.Ordinal))
            .Split(';', 2)[0];
        return (requestToken, antiforgeryCookie);
    }

    private static async Task<HttpResponseMessage> PostFormAsync(
        HttpClient client,
        string path,
        (string RequestToken, string AntiforgeryCookie) csrf,
        IEnumerable<KeyValuePair<string, string>> fields,
        string? authCookie = null)
    {
        var values = fields.ToList();
        values.Add(new KeyValuePair<string, string>("__RequestVerificationToken", csrf.RequestToken));
        using var request = new HttpRequestMessage(HttpMethod.Post, path)
        {
            Content = new FormUrlEncodedContent(values)
        };
        request.Headers.Add(
            "Cookie",
            string.Join("; ", new[] { csrf.AntiforgeryCookie, authCookie }
                .Where(cookie => !string.IsNullOrWhiteSpace(cookie))));
        return await client.SendAsync(request);
    }

    private static string GetCookie(HttpResponseMessage response, string name)
    {
        var header = response.Headers.GetValues("Set-Cookie")
            .FirstOrDefault(value => value.StartsWith($"{name}=", StringComparison.Ordinal));
        return header?.Split(';', 2)[0] ?? string.Empty;
    }

    private sealed class FakeLoginCommandHandler : ILoginCommandHandler
    {
        private readonly string _role;
        private readonly bool _succeeded;

        public FakeLoginCommandHandler(string role, bool succeeded)
        {
            _role = role;
            _succeeded = succeeded;
        }

        public Task<LoginResultDto> HandleAsync(
            HealthNexus.ApplicationLayer.Auth.Commands.LoginCommand command,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new LoginResultDto
            {
                Succeeded = _succeeded,
                Message = _succeeded ? "Login successful." : "Invalid email or password.",
                UserId = _succeeded ? 5 : null,
                FullName = _succeeded ? "Test User" : null,
                Email = _succeeded ? "user@example.com" : null,
                Role = _succeeded ? _role : null
            });
        }
    }
}
