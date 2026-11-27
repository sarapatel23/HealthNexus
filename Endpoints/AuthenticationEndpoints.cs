using System.Security.Claims;
using HealthNexus.ApplicationLayer.Auth.Commands;
using HealthNexus.ApplicationLayer.Auth.Handlers;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Antiforgery;

namespace HealthNexus.Endpoints;

public static class AuthenticationEndpoints
{
    public static IEndpointRouteBuilder MapAuthenticationEndpoints(
        this IEndpointRouteBuilder endpoints)
    {
        endpoints.MapPost("/auth/login", LoginAsync).AllowAnonymous();
        endpoints.MapPost("/auth/logout", LogoutAsync).RequireAuthorization();
        return endpoints;
    }

    private static async Task<IResult> LoginAsync(
        HttpContext httpContext,
        IAntiforgery antiforgery,
        ILoginCommandHandler loginHandler)
    {
        try
        {
            await antiforgery.ValidateRequestAsync(httpContext);
        }
        catch (AntiforgeryValidationException)
        {
            return Results.BadRequest();
        }
        var form = await httpContext.Request.ReadFormAsync(httpContext.RequestAborted);
        var result = await loginHandler.HandleAsync(
            new LoginCommand(form["Email"].ToString(), form["Password"].ToString()),
            httpContext.RequestAborted);

        if (!result.Succeeded || result.UserId is null || string.IsNullOrWhiteSpace(result.FullName))
        {
            return Results.Redirect("/login?error=invalid");
        }

        var claims = new List<Claim>
        {
            new(ClaimTypes.NameIdentifier, result.UserId.Value.ToString()),
            new(ClaimTypes.Name, result.FullName)
        };
        if (!string.IsNullOrWhiteSpace(result.Email))
        {
            claims.Add(new Claim(ClaimTypes.Email, result.Email));
        }
        if (!string.IsNullOrWhiteSpace(result.Role))
        {
            claims.Add(new Claim(ClaimTypes.Role, result.Role));
        }

        var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
        await httpContext.SignInAsync(
            CookieAuthenticationDefaults.AuthenticationScheme,
            new ClaimsPrincipal(identity),
            new AuthenticationProperties
            {
                AllowRefresh = true,
                IsPersistent = false
            });

        return Results.Redirect(result.Role == "Nurse" ? "/nurse" : "/dashboard");
    }

    private static async Task<IResult> LogoutAsync(
        HttpContext httpContext,
        IAntiforgery antiforgery)
    {
        try
        {
            await antiforgery.ValidateRequestAsync(httpContext);
        }
        catch (AntiforgeryValidationException)
        {
            return Results.BadRequest();
        }
        await httpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
        return Results.Redirect("/login");
    }
}
