using Microsoft.Extensions.Diagnostics.HealthChecks;
using Npgsql;

namespace IndustrialBackendDemo.Api.HealthChecks;

public sealed class DatabaseHealthCheck(
    NpgsqlDataSource dataSource
) : IHealthCheck
{
    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context,
        CancellationToken cancellationToken = default)
    {
        try
        {
            await using NpgsqlCommand command =
                dataSource.CreateCommand("SELECT 1");

            var result = await command.ExecuteScalarAsync(
                cancellationToken
            );

            if (Equals(result, 1))
            {
                return HealthCheckResult.Healthy(
                    "Database connection is available."
                );
            }

            return HealthCheckResult.Unhealthy(
                "Database health check returned an unexpected result."
            );
        }
        catch (Exception exception) when (
            exception is not OperationCanceledException
        )
        {
            return HealthCheckResult.Unhealthy(
                "Database connection check failed.",
                exception
            );
        }
    }
}
