using IndustrialBackendDemo.Application.Abstractions.Persistence;
using IndustrialBackendDemo.Application.AnalysisJobs.GetAnalysisJob;
using IndustrialBackendDemo.Application.Common.Results;
using IndustrialBackendDemo.Domain.AnalysisJobs;
using IndustrialBackendDemo.Domain.Devices;

namespace IndustrialBackendDemo.UnitTests.AnalysisJobs.GetAnalysisJob;

public sealed class GetAnalysisJobHandlerTests
{
    private static AnalysisJob CreateJob()
    {
        return new AnalysisJob(
            AnalysisJobId.New(),
            DeviceId.New()
        );
    }

    [Fact]
    public async Task HandleAsyncShouldReturnExistingAnalysisJob()
    {
        AnalysisJob job = CreateJob();

        FakeAnalysisJobRepository repository = new()
        {
            ExistingJob = job
        };

        GetAnalysisJobHandler handler = new(repository);

        Result<AnalysisJob> result = await handler.HandleAsync(
            new GetAnalysisJobQuery(job.Id)
        );

        Assert.True(result.IsSuccess);
        Assert.Same(job, result.Value);

        Assert.Equal(1, repository.GetByIdCallCount);
        Assert.Equal(job.Id, repository.RequestedJobId);
    }

    [Fact]
    public async Task HandleAsyncShouldReturnNotFoundWhenJobDoesNotExist()
    {
        FakeAnalysisJobRepository repository = new();

        GetAnalysisJobHandler handler = new(repository);

        Result<AnalysisJob> result = await handler.HandleAsync(
            new GetAnalysisJobQuery(AnalysisJobId.New())
        );

        Assert.True(result.IsFailure);
        Assert.Equal("AnalysisJob.NotFound", result.Error.Code);

        Assert.Equal(1, repository.GetByIdCallCount);
    }

    [Fact]
    public async Task HandleAsyncShouldPropagateRepositoryException()
    {
        InvalidOperationException expectedException = new(
            "Analysis job query failed."
        );

        FakeAnalysisJobRepository repository = new()
        {
            QueryException = expectedException
        };

        GetAnalysisJobHandler handler = new(repository);

        InvalidOperationException actualException =
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                handler.HandleAsync(
                    new GetAnalysisJobQuery(AnalysisJobId.New())
                )
            );

        Assert.Same(expectedException, actualException);
    }

    [Fact]
    public async Task HandleAsyncShouldPassCancellationTokenToRepository()
    {
        using CancellationTokenSource cancellationTokenSource = new();

        AnalysisJob job = CreateJob();

        FakeAnalysisJobRepository repository = new()
        {
            ExistingJob = job
        };

        GetAnalysisJobHandler handler = new(repository);

        await handler.HandleAsync(
            new GetAnalysisJobQuery(job.Id),
            cancellationTokenSource.Token
        );

        Assert.Equal(
            cancellationTokenSource.Token,
            repository.QueryCancellationToken
        );
    }

    [Fact]
    public async Task HandleAsyncShouldPropagateCancellation()
    {
        using CancellationTokenSource cancellationTokenSource = new();
        await cancellationTokenSource.CancelAsync();

        FakeAnalysisJobRepository repository = new();

        GetAnalysisJobHandler handler = new(repository);

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            handler.HandleAsync(
                new GetAnalysisJobQuery(AnalysisJobId.New()),
                cancellationTokenSource.Token
            )
        );

        Assert.Equal(1, repository.GetByIdCallCount);
    }

    [Fact]
    public async Task HandleAsyncShouldThrowWhenQueryIsNull()
    {
        FakeAnalysisJobRepository repository = new();

        GetAnalysisJobHandler handler = new(repository);

        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            handler.HandleAsync(null!)
        );

        Assert.Equal(0, repository.GetByIdCallCount);
    }

    private sealed class FakeAnalysisJobRepository : IAnalysisJobRepository
    {
        public AnalysisJob? ExistingJob { get; init; }

        public Exception? QueryException { get; init; }

        public int GetByIdCallCount { get; private set; }

        public AnalysisJobId RequestedJobId { get; private set; }

        public CancellationToken QueryCancellationToken { get; private set; }

        public Task<AnalysisJob?> GetByIdAsync(
            AnalysisJobId id,
            CancellationToken cancellationToken = default
        )
        {
            GetByIdCallCount++;
            RequestedJobId = id;
            QueryCancellationToken = cancellationToken;

            cancellationToken.ThrowIfCancellationRequested();

            if (QueryException is not null)
            {
                return Task.FromException<AnalysisJob?>(QueryException);
            }

            return Task.FromResult(ExistingJob);
        }

        public Task AddAsync(
            AnalysisJob job,
            CancellationToken cancellationToken = default
        )
        {
            throw new NotSupportedException();
        }

        public Task UpdateAsync(
            AnalysisJob job,
            CancellationToken cancellationToken = default
        )
        {
            throw new NotSupportedException();
        }
    }
}
