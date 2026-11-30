using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace IndustrialBackendDemo.IntegrationTests.Fixtures;

public sealed class HealthCheckApiFactory(
    string connectionString
) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(
        IWebHostBuilder builder)
    {
        builder.ConfigureAppConfiguration(
            (_, configuration) =>
            {
                Dictionary<string, string?> settings = new()
                {
                    ["Database:ConnectionString"] = connectionString,
                    ["Database:MigrateOnStartup"] = "false"
                };

                configuration.AddInMemoryCollection(settings);
            }
        );
    }
}
