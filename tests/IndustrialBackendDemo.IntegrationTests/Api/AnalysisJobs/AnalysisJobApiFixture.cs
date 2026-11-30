using System.Reflection;
using Npgsql;
using Testcontainers.PostgreSql;

namespace IndustrialBackendDemo.IntegrationTests.Api.AnalysisJobs;

public sealed class AnalysisJobApiFixture : IAsyncLifetime
{
    private readonly PostgreSqlContainer _postgres = new PostgreSqlBuilder()
        .WithImage("postgres:18-alpine")
        .WithDatabase("industrial_backend_tests")
        .WithUsername("postgres")
        .WithPassword("postgres")
        .Build();

    public string ConnectionString => _postgres.GetConnectionString();

    public async Task InitializeAsync()
    {
        await _postgres.StartAsync();
    }

    public async Task DisposeAsync()
    {
        await _postgres.DisposeAsync();
    }

    public async Task<string> CreateSchemaAsync()
    {
        var schemaName = $"test_{Guid.NewGuid():N}";

        await using NpgsqlConnection connection =
            new(ConnectionString);

        await connection.OpenAsync();

        await using NpgsqlCommand command = connection.CreateCommand();

        command.CommandText = $"""
            CREATE SCHEMA "{schemaName}";
            """;

        await command.ExecuteNonQueryAsync();

        return schemaName;
    }

    public async Task DropSchemaAsync(string schemaName)
    {
        await using NpgsqlConnection connection =
            new(ConnectionString);

        await connection.OpenAsync();

        await using NpgsqlCommand command = connection.CreateCommand();

        command.CommandText = $"""
            DROP SCHEMA IF EXISTS "{schemaName}" CASCADE;
            """;

        await command.ExecuteNonQueryAsync();
    }

    public async Task ApplyMigrationAsync(string schemaName)
    {
        var migration = await ReadMigrationAsync();

        await using NpgsqlConnection connection =
            new(ConnectionString);

        await connection.OpenAsync();

        await using NpgsqlTransaction transaction =
            await connection.BeginTransactionAsync();

        await using (NpgsqlCommand schemaCommand = connection.CreateCommand())
        {
            schemaCommand.Transaction = transaction;
            schemaCommand.CommandText = $"""
                SET LOCAL search_path TO "{schemaName}";
                """;

            await schemaCommand.ExecuteNonQueryAsync();
        }

        await using (NpgsqlCommand migrationCommand = connection.CreateCommand())
        {
            migrationCommand.Transaction = transaction;
            migrationCommand.CommandText = migration;

            await migrationCommand.ExecuteNonQueryAsync();
        }

        await transaction.CommitAsync();
    }

    private static async Task<string> ReadMigrationAsync()
    {
        Assembly assembly = typeof(IndustrialBackendDemo.Infrastructure.DependencyInjection).Assembly;

        var resourceName = assembly
            .GetManifestResourceNames()
            .Single(name => name.EndsWith(
                "001_initial_schema.sql",
                StringComparison.Ordinal
            ));

        await using Stream stream =
            assembly.GetManifestResourceStream(resourceName)
            ?? throw new InvalidOperationException(
                $"Migration resource '{resourceName}' was not found."
            );

        using StreamReader reader = new(stream);

        return await reader.ReadToEndAsync();
    }
}
