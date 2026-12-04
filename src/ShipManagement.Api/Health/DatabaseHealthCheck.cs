using Microsoft.Extensions.Diagnostics.HealthChecks;
using ShipManagement.Infrastructure.Data;

namespace ShipManagement.Api.Health;

/// <summary>Healthy when a database connection can be opened.</summary>
public sealed class DatabaseHealthCheck(SqlConnectionFactory connectionFactory) : IHealthCheck
{
    /// <summary>The name the check is registered and reported under.</summary>
    public const string Name = "database";

    public async Task<HealthCheckResult> CheckHealthAsync(
        HealthCheckContext context, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var connection = connectionFactory.Create();
            await connection.OpenAsync(cancellationToken);
            return HealthCheckResult.Healthy();
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            return HealthCheckResult.Unhealthy("The database cannot be reached.", exception);
        }
    }
}
