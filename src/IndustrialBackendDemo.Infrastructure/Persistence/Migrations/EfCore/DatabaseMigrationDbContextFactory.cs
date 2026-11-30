using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace IndustrialBackendDemo.Infrastructure.Persistence.Migrations;

public sealed class DatabaseMigrationDbContextFactory
    : IDesignTimeDbContextFactory<DatabaseMigrationDbContext>
{
    public DatabaseMigrationDbContext CreateDbContext(string[] args)
    {
        var connectionString =
            Environment.GetEnvironmentVariable(
                "INDUSTRIAL_BACKEND_CONNECTION_STRING"
            )
            ?? throw new InvalidOperationException(
                "Environment variable " +
                "'INDUSTRIAL_BACKEND_CONNECTION_STRING' is required."
            );

        DbContextOptions<DatabaseMigrationDbContext> options =
            new DbContextOptionsBuilder<DatabaseMigrationDbContext>()
                .UseNpgsql(
                    connectionString,
                    npgsqlOptions =>
                    {
                        npgsqlOptions.MigrationsHistoryTable(
                            "__EFMigrationsHistory"
                        );
                    }
                )
                .Options;

        return new DatabaseMigrationDbContext(options);
    }
}
