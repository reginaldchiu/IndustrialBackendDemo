using IndustrialBackendDemo.Application.Abstractions.Persistence;
using IndustrialBackendDemo.Application.Abstractions.Processing;
using IndustrialBackendDemo.Application.AnalysisJobs.CreateAnalysisJob;
using IndustrialBackendDemo.Application.Common.Results;
using IndustrialBackendDemo.Domain.AnalysisJobs;
using IndustrialBackendDemo.Domain.Devices;

namespace IndustrialBackendDemo.UnitTests.AnalysisJobs.CreateAnalysisJob;

public sealed class CreateAnalysisJobHandlerTests
{
    private static Device CreateDevice()
    {
        return new Device(
            DeviceId.New(),
            "Industrial Sensor",
            "SN-2026-0001"
        );
    }

    private static CreateAnalysisJobCommand CreateCommand(Device device)
    {
        return new CreateAnalysisJobCommand(device.Id);
    }

    private static CreateAnalysisJobHandler CreateHandler(
        FakeDeviceRepository deviceRepository,
        FakeAnalysisJobRepository jobRepository,
        FakeAnalysisJobQueue queue
    )
    {
        return new CreateAnalysisJobHandler(
            deviceRepository,
            jobRepository,
            queue
        );
    }

    [Fact]
    public async Task HandleAsyncShouldCreateAndEnqueueAnalysisJob()
    {
        Device device = CreateDevice();

        FakeDeviceRepository deviceRepository = new()
        {
            ExistingDevice = device
        };

        FakeAnalysisJobRepository jobRepository = new();
        FakeAnalysisJobQueue queue = new();

        CreateAnalysisJobHandler handler = CreateHandler(
            deviceRepository,
            jobRepository,
            queue
        );

        Result<AnalysisJob> result = await handler.HandleAsync(
            CreateCommand(device)
        );

        Assert.True(result.IsSuccess);
        Assert.False(result.IsFailure);

        AnalysisJob job = result.Value;

        Assert.NotEqual(Guid.Empty, job.Id.Value);
        Assert.Equal(device.Id, job.DeviceId);
        Assert.Equal(AnalysisJobStatus.Pending, job.Status);

        Assert.Null(job.StartedAtUtc);
        Assert.Null(job.CompletedAtUtc);
        Assert.Null(job.FailureReason);

        Assert.Equal(TimeSpan.Zero, job.CreatedAtUtc.Offset);

        Assert.Same(job, jobRepository.AddedJob);
        Assert.Equal(job.Id, queue.EnqueuedJobId);

        Assert.Equal(1, deviceRepository.GetByIdCallCount);
        Assert.Equal(1, jobRepository.AddCallCount);
        Assert.Equal(1, queue.EnqueueCallCount);
    }

    [Fact]
    public async Task HandleAsyncShouldReturnDeviceNotFoundWhenDeviceDoesNotExist()
    {
        FakeDeviceRepository deviceRepository = new();
        FakeAnalysisJobRepository jobRepository = new();
        FakeAnalysisJobQueue queue = new();

        CreateAnalysisJobHandler handler = CreateHandler(
            deviceRepository,
            jobRepository,
            queue
        );

        CreateAnalysisJobCommand command = new(DeviceId.New());

        Result<AnalysisJob> result = await handler.HandleAsync(command);

        Assert.True(result.IsFailure);
        Assert.Equal("Device.NotFound", result.Error.Code);

        Assert.Equal(1, deviceRepository.GetByIdCallCount);
        Assert.Equal(0, jobRepository.AddCallCount);
        Assert.Equal(0, queue.EnqueueCallCount);

        Assert.Null(jobRepository.AddedJob);
        Assert.Null(queue.EnqueuedJobId);
    }

    [Fact]
    public async Task HandleAsyncShouldPassDeviceIdToRepository()
    {
        Device device = CreateDevice();

        FakeDeviceRepository deviceRepository = new()
        {
            ExistingDevice = device
        };

        FakeAnalysisJobRepository jobRepository = new();
        FakeAnalysisJobQueue queue = new();

        CreateAnalysisJobHandler handler = CreateHandler(
            deviceRepository,
            jobRepository,
            queue
        );

        await handler.HandleAsync(CreateCommand(device));

        Assert.Equal(
            device.Id,
            deviceRepository.RequestedDeviceId
        );
    }

    [Fact]
    public async Task HandleAsyncShouldPropagateDeviceRepositoryException()
    {
        InvalidOperationException expectedException = new(
            "Device repository failed."
        );

        FakeDeviceRepository deviceRepository = new()
        {
            QueryException = expectedException
        };

        FakeAnalysisJobRepository jobRepository = new();
        FakeAnalysisJobQueue queue = new();

        CreateAnalysisJobHandler handler = CreateHandler(
            deviceRepository,
            jobRepository,
            queue
        );

        InvalidOperationException actualException =
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                handler.HandleAsync(
                    new CreateAnalysisJobCommand(DeviceId.New())
                )
            );

        Assert.Same(expectedException, actualException);
        Assert.Equal(0, jobRepository.AddCallCount);
        Assert.Equal(0, queue.EnqueueCallCount);
    }

    [Fact]
    public async Task HandleAsyncShouldPropagateAnalysisJobRepositoryException()
    {
        Device device = CreateDevice();

        InvalidOperationException expectedException = new(
            "Analysis job repository failed."
        );

        FakeDeviceRepository deviceRepository = new()
        {
            ExistingDevice = device
        };

        FakeAnalysisJobRepository jobRepository = new()
        {
            AddException = expectedException
        };

        FakeAnalysisJobQueue queue = new();

        CreateAnalysisJobHandler handler = CreateHandler(
            deviceRepository,
            jobRepository,
            queue
        );

        InvalidOperationException actualException =
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                handler.HandleAsync(CreateCommand(device))
            );

        Assert.Same(expectedException, actualException);

        Assert.Equal(1, jobRepository.AddCallCount);
        Assert.Equal(0, queue.EnqueueCallCount);
    }

    [Fact]
    public async Task HandleAsyncShouldPropagateQueueException()
    {
        Device device = CreateDevice();

        InvalidOperationException expectedException = new(
            "Analysis job queue failed."
        );

        FakeDeviceRepository deviceRepository = new()
        {
            ExistingDevice = device
        };

        FakeAnalysisJobRepository jobRepository = new();

        FakeAnalysisJobQueue queue = new()
        {
            EnqueueException = expectedException
        };

        CreateAnalysisJobHandler handler = CreateHandler(
            deviceRepository,
            jobRepository,
            queue
        );

        InvalidOperationException actualException =
            await Assert.ThrowsAsync<InvalidOperationException>(() =>
                handler.HandleAsync(CreateCommand(device))
            );

        Assert.Same(expectedException, actualException);

        // The job is persisted before enqueueing.
        Assert.NotNull(jobRepository.AddedJob);

        Assert.Equal(1, jobRepository.AddCallCount);
        Assert.Equal(1, queue.EnqueueCallCount);
    }

    [Fact]
    public async Task HandleAsyncShouldPropagateCancellationDuringDeviceQuery()
    {
        using CancellationTokenSource cancellationTokenSource = new();
        await cancellationTokenSource.CancelAsync();

        FakeDeviceRepository deviceRepository = new();
        FakeAnalysisJobRepository jobRepository = new();
        FakeAnalysisJobQueue queue = new();

        CreateAnalysisJobHandler handler = CreateHandler(
            deviceRepository,
            jobRepository,
            queue
        );

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            handler.HandleAsync(
                new CreateAnalysisJobCommand(DeviceId.New()),
                cancellationTokenSource.Token
            )
        );

        Assert.Equal(1, deviceRepository.GetByIdCallCount);
        Assert.Equal(0, jobRepository.AddCallCount);
        Assert.Equal(0, queue.EnqueueCallCount);
    }

    [Fact]
    public async Task HandleAsyncShouldPassCancellationTokenToDependencies()
    {
        Device device = CreateDevice();

        using CancellationTokenSource cancellationTokenSource = new();

        FakeDeviceRepository deviceRepository = new()
        {
            ExistingDevice = device
        };

        FakeAnalysisJobRepository jobRepository = new();
        FakeAnalysisJobQueue queue = new();

        CreateAnalysisJobHandler handler = CreateHandler(
            deviceRepository,
            jobRepository,
            queue
        );

        await handler.HandleAsync(
            CreateCommand(device),
            cancellationTokenSource.Token
        );

        Assert.Equal(
            cancellationTokenSource.Token,
            deviceRepository.QueryCancellationToken
        );

        Assert.Equal(
            cancellationTokenSource.Token,
            jobRepository.AddCancellationToken
        );

        Assert.Equal(
            cancellationTokenSource.Token,
            queue.EnqueueCancellationToken
        );
    }

    [Fact]
    public async Task HandleAsyncShouldThrowWhenCommandIsNull()
    {
        FakeDeviceRepository deviceRepository = new();
        FakeAnalysisJobRepository jobRepository = new();
        FakeAnalysisJobQueue queue = new();

        CreateAnalysisJobHandler handler = CreateHandler(
            deviceRepository,
            jobRepository,
            queue
        );

        await Assert.ThrowsAsync<ArgumentNullException>(() =>
            handler.HandleAsync(null!)
        );

        Assert.Equal(0, deviceRepository.GetByIdCallCount);
        Assert.Equal(0, jobRepository.AddCallCount);
        Assert.Equal(0, queue.EnqueueCallCount);
    }

    private sealed class FakeDeviceRepository : IDeviceRepository
    {
        public Device? ExistingDevice { get; init; }

        public Exception? QueryException { get; init; }

        public int GetByIdCallCount { get; private set; }

        public DeviceId RequestedDeviceId { get; private set; }

        public CancellationToken QueryCancellationToken { get; private set; }

        public Task<Device?> GetByIdAsync(
            DeviceId id,
            CancellationToken cancellationToken = default
        )
        {
            GetByIdCallCount++;
            RequestedDeviceId = id;
            QueryCancellationToken = cancellationToken;

            cancellationToken.ThrowIfCancellationRequested();

            if (QueryException is not null)
            {
                return Task.FromException<Device?>(QueryException);
            }

            return Task.FromResult(ExistingDevice);
        }

        public Task AddAsync(
            Device device,
            CancellationToken cancellationToken = default
        )
        {
            throw new NotSupportedException();
        }

        public Task<Device?> GetBySerialNumberAsync(
            string serialNumber,
            CancellationToken cancellationToken = default
        )
        {
            throw new NotSupportedException();
        }

        public Task UpdateAsync(
            Device device,
            CancellationToken cancellationToken = default
        )
        {
            throw new NotSupportedException();
        }
    }

    private sealed class FakeAnalysisJobRepository : IAnalysisJobRepository
    {
        public AnalysisJob? AddedJob { get; private set; }

        public Exception? AddException { get; init; }

        public int AddCallCount { get; private set; }

        public CancellationToken AddCancellationToken { get; private set; }

        public Task AddAsync(
            AnalysisJob job,
            CancellationToken cancellationToken = default
        )
        {
            AddCallCount++;
            AddCancellationToken = cancellationToken;

            cancellationToken.ThrowIfCancellationRequested();

            if (AddException is not null)
            {
                return Task.FromException(AddException);
            }

            AddedJob = job;

            return Task.CompletedTask;
        }

        public Task<AnalysisJob?> GetByIdAsync(
            AnalysisJobId id,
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

    private sealed class FakeAnalysisJobQueue : IAnalysisJobQueue
    {
        public AnalysisJobId? EnqueuedJobId { get; private set; }

        public Exception? EnqueueException { get; init; }

        public int EnqueueCallCount { get; private set; }

        public CancellationToken EnqueueCancellationToken { get; private set; }

        public ValueTask EnqueueAsync(
            AnalysisJobId jobId,
            CancellationToken cancellationToken = default
        )
        {
            EnqueueCallCount++;
            EnqueueCancellationToken = cancellationToken;

            cancellationToken.ThrowIfCancellationRequested();

            if (EnqueueException is not null)
            {
                return ValueTask.FromException(EnqueueException);
            }

            EnqueuedJobId = jobId;

            return ValueTask.CompletedTask;
        }
    }
}
