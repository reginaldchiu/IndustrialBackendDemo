
using IndustrialBackendDemo.Infrastructure.Persistence.Migrations;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace IndustrialBackendDemo.IntegrationTests.Fixtures;

public sealed class PostgreSqlTestDatabase : IAsyncDisposable
{
    private readonly string _adminConnectionString;
    private readonly string _schemaName;

    private bool _disposed;

    private PostgreSqlTestDatabase(
        string adminConnectionString,
        string schemaName,
        string connectionString,
        NpgsqlConnection connection)
    {
        _adminConnectionString = adminConnectionString;
        _schemaName = schemaName;
        ConnectionString = connectionString;
        Connection = connection;
    }

    public string ConnectionString { get; }

    public NpgsqlConnection Connection { get; }

    public static async Task<PostgreSqlTestDatabase> CreateAsync(
        string adminConnectionString,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(
            adminConnectionString
        );

        var schemaName = $"test_{Guid.NewGuid():N}";

        await CreateSchemaAsync(
            adminConnectionString,
            schemaName,
            cancellationToken
        );

        NpgsqlConnectionStringBuilder builder = new(
            adminConnectionString
        )
        {
            SearchPath = schemaName
        };

        var connectionString = builder.ConnectionString;

        try
        {
            await ApplyMigrateAsync(
                connectionString,
                cancellationToken
            );

            NpgsqlConnection connection = new(connectionString);

            try
            {
                await connection.OpenAsync(cancellationToken);

                return new PostgreSqlTestDatabase(
                    adminConnectionString,
                    schemaName,
                    connectionString,
                    connection
                );
            }
            catch
            {
                await connection.DisposeAsync();
                throw;
            }
        }
        catch
        {
            await DropSchemaAsync(
                adminConnectionString,
                schemaName
            );

            throw;
        }
    }

    private static async Task ApplyMigrateAsync(
        string connectionString,
        CancellationToken cancellationToken)
    {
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

        await using DatabaseMigrationDbContext dbContext = new(options);

        await dbContext.Database.MigrateAsync(
            cancellationToken
        );
    }

    private static async Task CreateSchemaAsync(
        string connectionString,
        string schemaName,
        CancellationToken cancellationToken)
    {
        await using NpgsqlConnection connection = new(
            connectionString
        );

        await connection.OpenAsync(cancellationToken);

        await using NpgsqlCommand command = connection.CreateCommand();

        command.CommandText = $"""
            CREATE SCHEMA "{schemaName}";
            """;

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static async Task DropSchemaAsync(
        string connectionString,
        string schemaName)
    {
        await using NpgsqlConnection connection = new(
            connectionString
        );

        await connection.OpenAsync();

        await using NpgsqlCommand command = connection.CreateCommand();

        command.CommandText = $"""
            DROP SCHEMA IF EXISTS "{schemaName}" CASCADE;
            """;

        await command.ExecuteNonQueryAsync();
    }

    public async ValueTask DisposeAsync()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;

        await Connection.DisposeAsync();

        await DropSchemaAsync(
            _adminConnectionString,
            _schemaName
        );
    }

    public async Task MigrateAsync(
    CancellationToken cancellationToken = default)
    {
        await using DatabaseMigrationDbContext dbContext =
            CreateDbContext();

        await dbContext.Database.MigrateAsync(cancellationToken);
    }

    public async Task MigrateToInitialDatabaseAsync(
        CancellationToken cancellationToken = default)
    {
        await using DatabaseMigrationDbContext dbContext =
            CreateDbContext();

        await dbContext.Database.MigrateAsync(
            Microsoft.EntityFrameworkCore.Migrations.Migration.InitialDatabase,
            cancellationToken
        );
    }

    private DatabaseMigrationDbContext CreateDbContext()
    {
        DbContextOptions<DatabaseMigrationDbContext> options =
            new DbContextOptionsBuilder<DatabaseMigrationDbContext>()
                .UseNpgsql(
                    ConnectionString,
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
