using IndustrialBackendDemo.Application.Abstractions.Persistence;
using IndustrialBackendDemo.Application.Common.Results;
using IndustrialBackendDemo.Domain.AnalysisJobs;

namespace IndustrialBackendDemo.Application.AnalysisJobs.GetAnalysisJob;

public sealed class GetAnalysisJobHandler(IAnalysisJobRepository analysisJobRepository)
{
    private static readonly ApplicationError _analysisJobNotFoundError = new("AnalysisJob.NotFound", "The specified analysis job was not found.");

    public async Task<Result<AnalysisJob>> HandleAsync(GetAnalysisJobQuery query, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        AnalysisJob? job = await analysisJobRepository.GetByIdAsync(query.Id, cancellationToken);

        if (job is null)
        {
            return Result<AnalysisJob>.Failure(_analysisJobNotFoundError);
        }

        return Result<AnalysisJob>.Success(job);
    }
}
