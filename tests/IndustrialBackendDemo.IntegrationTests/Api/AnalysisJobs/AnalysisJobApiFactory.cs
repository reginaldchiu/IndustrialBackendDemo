using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.Configuration;

namespace IndustrialBackendDemo.IntegrationTests.Api.AnalysisJobs;

public sealed class AnalysisJobApiFactory(
    string connectionString
) : WebApplicationFactory<Program>
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");

        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            Dictionary<string, string?> settings = new()
            {
                ["Database:ConnectionString"] = connectionString,
                ["Database:MigrateOnStartup"] = "false"
            };

            configuration.AddInMemoryCollection(settings);
        });
    }
}
