using IndustrialBackendDemo.IntegrationTests.Fixtures;
using Npgsql;
using System.Net;

namespace IndustrialBackendDemo.IntegrationTests.Api;

public sealed class HealthCheckApiTests(
    PostgreSqlFixture postgres
) : IClassFixture<PostgreSqlFixture>
{
    [Fact]
    public async Task ReadyEndpointReturnsHealthyWhenDatabaseIsAvailable()
    {
        await using HealthCheckApiFactory factory =
            new(postgres.ConnectionString);

        using HttpClient client = factory.CreateClient();

        using HttpResponseMessage response =
            await client.GetAsync("/health/ready");

        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", content.Trim());
    }

    [Fact]
    public async Task ReadyEndpointReturnsUnhealthyWhenDatabaseIsUnavailable()
    {
        var unavailableConnectionString =
            CreateUnavailableConnectionString();

        await using HealthCheckApiFactory factory =
            new(unavailableConnectionString);

        using HttpClient client = factory.CreateClient();

        using HttpResponseMessage response =
            await client.GetAsync("/health/ready");

        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(
            HttpStatusCode.ServiceUnavailable,
            response.StatusCode
        );

        Assert.Equal("Unhealthy", content.Trim());
    }

    [Fact]
    public async Task LiveEndpointReturnsHealthyWhenDatabaseIsUnavailable()
    {
        var unavailableConnectionString =
            CreateUnavailableConnectionString();

        await using HealthCheckApiFactory factory =
            new(unavailableConnectionString);

        using HttpClient client = factory.CreateClient();

        using HttpResponseMessage response =
            await client.GetAsync("/health/live");

        var content = await response.Content.ReadAsStringAsync();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal("Healthy", content.Trim());
    }

    private string CreateUnavailableConnectionString()
    {
        NpgsqlConnectionStringBuilder builder = new(
            postgres.ConnectionString
        )
        {
            Host = "127.0.0.1",
            Port = 1,
            Timeout = 1
        };

        return builder.ConnectionString;
    }
}
