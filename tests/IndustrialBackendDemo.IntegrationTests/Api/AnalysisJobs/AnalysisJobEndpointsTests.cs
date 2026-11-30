using System.Net;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using IndustrialBackendDemo.Api.Contracts.AnalysisJobs;
using IndustrialBackendDemo.Api.Contracts.Devices;
using Microsoft.AspNetCore.Mvc;
using Npgsql;

namespace IndustrialBackendDemo.IntegrationTests.Api.AnalysisJobs;

public sealed class AnalysisJobEndpointsTests(
    AnalysisJobApiFixture fixture
) : IClassFixture<AnalysisJobApiFixture>
{
    private static readonly JsonSerializerOptions _jsonOptions =
        new(JsonSerializerDefaults.Web);

    private async Task<TestContext> CreateContextAsync()
    {
        var schema = await fixture.CreateSchemaAsync();

        try
        {
            await fixture.ApplyMigrationAsync(schema);

            var connectionString = CreateSchemaConnectionString(
                fixture.ConnectionString,
                schema
            );

            AnalysisJobApiFactory factory = new(connectionString);

            HttpClient client = factory.CreateClient();

            return new TestContext(
                fixture,
                schema,
                factory,
                client
            );
        }
        catch
        {
            await fixture.DropSchemaAsync(schema);
            throw;
        }
    }

    private static string CreateSchemaConnectionString(
        string connectionString,
        string schemaName
    )
    {
        NpgsqlConnectionStringBuilder builder = new(connectionString)
        {
            SearchPath = schemaName
        };

        return builder.ConnectionString;
    }

    private static async Task<Guid> RegisterDeviceAsync(HttpClient client)
    {
        HttpResponseMessage response = await client.PostAsJsonAsync(
            "/api/devices",
            new
            {
                Name = "Analysis Test Device",
                SerialNumber = $"ANALYSIS-{Guid.NewGuid():N}"
            }
        );

        response.EnsureSuccessStatusCode();

        DeviceResponse? device =
            await response.Content.ReadFromJsonAsync<DeviceResponse>(
                _jsonOptions
            );

        Assert.NotNull(device);

        return device.Id;
    }

    private static async Task<HttpResponseMessage> CreateJobAsync(
        HttpClient client,
        Guid deviceId
    )
    {
        return await client.PostAsJsonAsync(
            "/api/analysis-jobs",
            new CreateAnalysisJobRequest(deviceId)
        );
    }

    [Fact]
    public async Task CreateAnalysisJobShouldReturnAcceptedAndLocation()
    {
        await using TestContext context = await CreateContextAsync();

        Guid deviceId = await RegisterDeviceAsync(context.Client);

        HttpResponseMessage response = await CreateJobAsync(
            context.Client,
            deviceId
        );

        Assert.Equal(HttpStatusCode.Accepted, response.StatusCode);

        Assert.NotNull(response.Headers.Location);

        Assert.StartsWith(
            "/api/analysis-jobs/",
            response.Headers.Location!.OriginalString
        );

        AnalysisJobResponse? job =
            await response.Content.ReadFromJsonAsync<AnalysisJobResponse>(
                _jsonOptions
            );

        Assert.NotNull(job);
        Assert.NotEqual(Guid.Empty, job.Id);
        Assert.Equal(deviceId, job.DeviceId);
        Assert.Equal("Pending", job.Status);
        Assert.Equal(TimeSpan.Zero, job.CreatedAtUtc.Offset);
        Assert.Null(job.StartedAtUtc);
        Assert.Null(job.CompletedAtUtc);
        Assert.Null(job.FailureReason);
    }

    [Fact]
    public async Task CreateAnalysisJobShouldReturnNotFoundWhenDeviceDoesNotExist()
    {
        await using TestContext context = await CreateContextAsync();

        HttpResponseMessage response = await CreateJobAsync(
            context.Client,
            Guid.NewGuid()
        );

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        ProblemDetails? problem =
            await response.Content.ReadFromJsonAsync<ProblemDetails>(
                _jsonOptions
            );

        Assert.NotNull(problem);
        Assert.Equal("Device not found", problem.Title);
        Assert.Equal("Device.NotFound", problem.Extensions["code"]?.ToString());
    }

    [Fact]
    public async Task CreateAnalysisJobShouldReturnBadRequestWhenBodyIsEmpty()
    {
        await using TestContext context = await CreateContextAsync();

        using StringContent content = new(
            string.Empty,
            Encoding.UTF8,
            "application/json"
        );

        HttpResponseMessage response = await context.Client.PostAsync(
            "/api/analysis-jobs",
            content
        );

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task CreateAnalysisJobShouldReturnBadRequestWhenDeviceIdIsEmpty()
    {
        await using TestContext context = await CreateContextAsync();

        HttpResponseMessage response = await CreateJobAsync(
            context.Client,
            Guid.Empty
        );

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetAnalysisJobShouldReturnBadRequestWhenIdIsInvalid()
    {
        await using TestContext context = await CreateContextAsync();

        HttpResponseMessage response = await context.Client.GetAsync(
            "/api/analysis-jobs/not-a-guid"
        );

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetAnalysisJobShouldReturnBadRequestWhenIdIsEmpty()
    {
        await using TestContext context = await CreateContextAsync();

        HttpResponseMessage response = await context.Client.GetAsync(
            $"/api/analysis-jobs/{Guid.Empty}"
        );

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
    }

    [Fact]
    public async Task GetAnalysisJobShouldReturnNotFoundWhenJobDoesNotExist()
    {
        await using TestContext context = await CreateContextAsync();

        HttpResponseMessage response = await context.Client.GetAsync(
            $"/api/analysis-jobs/{Guid.NewGuid()}"
        );

        Assert.Equal(HttpStatusCode.NotFound, response.StatusCode);

        ProblemDetails? problem =
            await response.Content.ReadFromJsonAsync<ProblemDetails>(
                _jsonOptions
            );

        Assert.NotNull(problem);
        Assert.Equal("Analysis job not found", problem.Title);
        Assert.Equal(
            "AnalysisJob.NotFound",
            problem.Extensions["code"]?.ToString()
        );
    }

    [Fact]
    public async Task CreateAnalysisJobShouldBeProcessedByBackgroundWorker()
    {
        await using TestContext context = await CreateContextAsync();

        Guid deviceId = await RegisterDeviceAsync(context.Client);

        HttpResponseMessage createResponse = await CreateJobAsync(
            context.Client,
            deviceId
        );

        Assert.Equal(HttpStatusCode.Accepted, createResponse.StatusCode);
        Assert.NotNull(createResponse.Headers.Location);

        AnalysisJobResponse? createdJob =
            await createResponse.Content.ReadFromJsonAsync<AnalysisJobResponse>(
                _jsonOptions
            );

        Assert.NotNull(createdJob);

        var location = createResponse.Headers.Location!.OriginalString;

        using CancellationTokenSource timeout =
            new(TimeSpan.FromSeconds(10));

        AnalysisJobResponse? currentJob = null;

        while (!timeout.IsCancellationRequested)
        {
            HttpResponseMessage getResponse = await context.Client.GetAsync(
                location,
                timeout.Token
            );

            getResponse.EnsureSuccessStatusCode();

            currentJob =
                await getResponse.Content.ReadFromJsonAsync<AnalysisJobResponse>(
                    _jsonOptions,
                    timeout.Token
                );

            Assert.NotNull(currentJob);

            if (currentJob.Status is "Succeeded" or "Failed")
            {
                break;
            }

            await Task.Delay(
                TimeSpan.FromMilliseconds(50),
                timeout.Token
            );
        }

        Assert.NotNull(currentJob);
        Assert.Equal("Succeeded", currentJob.Status);
        Assert.Equal(createdJob.Id, currentJob.Id);
        Assert.Equal(deviceId, currentJob.DeviceId);

        Assert.NotNull(currentJob.StartedAtUtc);
        Assert.NotNull(currentJob.CompletedAtUtc);
        Assert.Null(currentJob.FailureReason);

        Assert.True(
            currentJob.CompletedAtUtc >= currentJob.StartedAtUtc
        );
    }

    private sealed class TestContext(
        AnalysisJobApiFixture fixture,
        string schema,
        AnalysisJobApiFactory factory,
        HttpClient client
    ) : IAsyncDisposable
    {
        public HttpClient Client { get; } = client;

        public async ValueTask DisposeAsync()
        {
            Client.Dispose();

            await factory.DisposeAsync();

            await fixture.DropSchemaAsync(schema);
        }
    }
}
