using HealthNexus.Infrastructure.Data;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace HealthNexus;

public sealed class DatabaseHealthCheck : IHealthCheck
{
    private readonly HealthNexusDbContext _context;

    public DatabaseHealthCheck(HealthNexusDbContext context)
    {
        _context = context;
    }

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            var canConnect = await _context.Database.CanConnectAsync(cancellationToken);
            return canConnect
                ? HealthCheckResult.Healthy("Database is reachable.")
                : HealthCheckResult.Unhealthy("Database is unreachable.");
        }
        catch (Exception)
        {
            return HealthCheckResult.Unhealthy("Database health check failed.");
        }
    }
}
