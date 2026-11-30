using IndustrialBackendDemo.Domain.AnalysisJobs;

namespace IndustrialBackendDemo.Api.Contracts.AnalysisJobs;

public sealed record AnalysisJobResponse(
    Guid Id,
    Guid DeviceId,
    string Status,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? StartedAtUtc,
    DateTimeOffset? CompletedAtUtc,
    string? FailureReason
)
{
    public static AnalysisJobResponse FromDomain(AnalysisJob job)
    {
        ArgumentNullException.ThrowIfNull(job);

        return new AnalysisJobResponse(
            job.Id.Value,
            job.DeviceId.Value,
            job.Status.ToString(),
            job.CreatedAtUtc,
            job.StartedAtUtc,
            job.CompletedAtUtc,
            job.FailureReason
        );
    }
};
