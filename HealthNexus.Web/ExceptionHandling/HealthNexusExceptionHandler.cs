using Microsoft.AspNetCore.Diagnostics;
using Microsoft.AspNetCore.Mvc;

namespace HealthNexus.ExceptionHandling;

public sealed class HealthNexusExceptionHandler : IExceptionHandler
{
    private readonly ILogger<HealthNexusExceptionHandler> _logger;

    public HealthNexusExceptionHandler(
        ILogger<HealthNexusExceptionHandler> logger)
    {
        _logger = logger;
    }

    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext,
        Exception exception,
        CancellationToken cancellationToken)
    {
        _logger.LogError(
            new EventId(7901, "UnhandledRequestFailure"),
            "Unhandled request failure. TraceId={TraceId}",
            httpContext.TraceIdentifier);

        httpContext.Response.StatusCode = StatusCodes.Status500InternalServerError;
        httpContext.Response.ContentType = "application/problem+json";
        await httpContext.Response.WriteAsJsonAsync(
            new ProblemDetails
            {
                Status = StatusCodes.Status500InternalServerError,
                Title = "An unexpected error occurred.",
                Detail = "Please try again.",
                Instance = httpContext.Request.Path
            },
            cancellationToken);

        return true;
    }
}
