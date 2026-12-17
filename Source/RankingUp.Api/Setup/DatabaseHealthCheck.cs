using Microsoft.Extensions.Diagnostics.HealthChecks;
using RankingUp.Infrastructure.Persistence;

namespace RankingUp.Api.Setup;

public sealed class DatabaseHealthCheck(DbFactory dbFactory) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using var connection = dbFactory.CreateConnection();
            await connection.OpenAsync(cancellationToken);

            return HealthCheckResult.Healthy();
        }
        catch (Exception exception)
        {
            return HealthCheckResult.Unhealthy("Database connection failed.", exception);
        }
    }
}
