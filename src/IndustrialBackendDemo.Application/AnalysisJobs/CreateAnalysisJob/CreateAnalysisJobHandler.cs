using IndustrialBackendDemo.Application.Abstractions.Persistence;
using IndustrialBackendDemo.Application.Abstractions.Processing;
using IndustrialBackendDemo.Application.Common.Results;
using IndustrialBackendDemo.Domain.AnalysisJobs;
using IndustrialBackendDemo.Domain.Devices;

namespace IndustrialBackendDemo.Application.AnalysisJobs.CreateAnalysisJob;

public sealed class CreateAnalysisJobHandler(IDeviceRepository deviceRepository, IAnalysisJobRepository analysisJobRepository, IAnalysisJobQueue analysisJobQueue)
{
    private static readonly ApplicationError _deviceNotFoundError = new("Device.NotFound", "The specified device was not found.");

    public async Task<Result<AnalysisJob>> HandleAsync(CreateAnalysisJobCommand command, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(command);

        Device? device = await deviceRepository.GetByIdAsync(command.DeviceId, cancellationToken);

        if (device is null)
        {
            return Result<AnalysisJob>.Failure(_deviceNotFoundError);
        }

        AnalysisJob job = new(AnalysisJobId.New(), command.DeviceId);

        await analysisJobRepository.AddAsync(job, cancellationToken);

        await analysisJobQueue.EnqueueAsync(job.Id, cancellationToken);

        return Result<AnalysisJob>.Success(job);
    }
}
