using IndustrialBackendDemo.Api.Endpoints.AnalysisJobs;
using IndustrialBackendDemo.Api.Endpoints.Devices;
using IndustrialBackendDemo.Api.HealthChecks;
using IndustrialBackendDemo.Application;
using IndustrialBackendDemo.Infrastructure;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;

WebApplicationBuilder builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplication();
builder.Services.AddInfrastructure(builder.Configuration);

builder.Services.AddProblemDetails();

builder.Services.AddHealthChecks()
    .AddCheck<DatabaseHealthCheck>("database", tags: ["ready"]);

builder.Services.AddOpenApi();

WebApplication app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.MapHealthChecks("/health/live", new HealthCheckOptions
{
    Predicate = _ => false
});
app.MapHealthChecks("/health/ready", new HealthCheckOptions
{
    Predicate = check => check.Tags.Contains("ready")
});

app.MapDeviceEndpoints();
app.MapAnalysisJobEndpoints();

app.Run();

public partial class Program { }
