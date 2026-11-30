using IndustrialBackendDemo.Infrastructure.Persistence;
using IndustrialBackendDemo.Infrastructure.Persistence.Migrations;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace IndustrialBackendDemo.Infrastructure.BackgroundProcessing;

public sealed partial class DatabaseMigrationHostedService(
    IServiceScopeFactory scopeFactory,
    IOptions<DatabaseOptions> databaseOptions,
    ILogger<DatabaseMigrationHostedService> logger
) : IHostedService
{
    public async Task StartAsync(CancellationToken cancellationToken)
    {
        if (!databaseOptions.Value.MigrateOnStartup)
        {
            LogMigrationDisabled(logger);
            return;
        }

        LogMigrationStarted(logger);

        await using AsyncServiceScope scope =
            scopeFactory.CreateAsyncScope();

        DatabaseMigrationDbContext dbContext =
            scope.ServiceProvider.GetRequiredService<
                DatabaseMigrationDbContext
            >();

        await dbContext.Database.MigrateAsync(cancellationToken);

        LogMigrationCompleted(logger);
    }

    public Task StopAsync(CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Database migration on startup is disabled."
    )]
    private static partial void LogMigrationDisabled(
        ILogger logger
    );

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Starting database migration."
    )]
    private static partial void LogMigrationStarted(
        ILogger logger
    );

    [LoggerMessage(
        Level = LogLevel.Information,
        Message = "Database migration completed successfully."
    )]
    private static partial void LogMigrationCompleted(
        ILogger logger
    );
}
