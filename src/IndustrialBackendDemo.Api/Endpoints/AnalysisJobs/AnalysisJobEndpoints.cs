using IndustrialBackendDemo.Api.Contracts.AnalysisJobs;
using IndustrialBackendDemo.Application.AnalysisJobs.CreateAnalysisJob;
using IndustrialBackendDemo.Application.AnalysisJobs.GetAnalysisJob;
using IndustrialBackendDemo.Application.Common.Results;
using IndustrialBackendDemo.Domain.AnalysisJobs;
using IndustrialBackendDemo.Domain.Devices;

namespace IndustrialBackendDemo.Api.Endpoints.AnalysisJobs;

public static class AnalysisJobEndpoints
{
    private const string _getAnalysisJobRouteName = "GetAnalysisJobById";

    public static IEndpointRouteBuilder MapAnalysisJobEndpoints(
        this IEndpointRouteBuilder endpoints
    )
    {
        RouteGroupBuilder group = endpoints
            .MapGroup("/api/analysis-jobs")
            .WithTags("Analysis Jobs");

        group.MapPost("/", CreateAnalysisJob)
            .WithName("CreateAnalysisJob")
            .WithSummary("Create an analysis job")
            .Produces<AnalysisJobResponse>(StatusCodes.Status202Accepted)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        group.MapGet("/{id}", GetAnalysisJob)
            .WithName(_getAnalysisJobRouteName)
            .WithSummary("Get an analysis job by ID")
            .Produces<AnalysisJobResponse>(StatusCodes.Status200OK)
            .ProducesValidationProblem()
            .ProducesProblem(StatusCodes.Status404NotFound);

        return endpoints;
    }

    private static async Task<IResult> CreateAnalysisJob(
        CreateAnalysisJobRequest? request,
        CreateAnalysisJobHandler handler,
        LinkGenerator linkGenerator,
        HttpContext httpContext
    )
    {
        if (request is null)
        {
            return Results.ValidationProblem(
                new Dictionary<string, string[]>
                {
                    ["request"] = ["A request body is required."]
                }
            );
        }

        if (request.DeviceId == Guid.Empty)
        {
            return Results.ValidationProblem(
                new Dictionary<string, string[]>
                {
                    [nameof(request.DeviceId)] =
                    [
                        "A valid, non-empty device ID is required."
                    ]
                }
            );
        }

        CreateAnalysisJobCommand command = new(
            new DeviceId(request.DeviceId)
        );

        Result<AnalysisJob> result = await handler.HandleAsync(
            command,
            httpContext.RequestAborted
        );

        if (result.IsFailure)
        {
            return MapApplicationError(result.Error);
        }

        var response =
            AnalysisJobResponse.FromDomain(result.Value);

        var location = linkGenerator.GetPathByName(
            httpContext,
            _getAnalysisJobRouteName,
            new { id = response.Id }
        );

        if (location is null)
        {
            throw new InvalidOperationException(
                $"Could not generate the '{_getAnalysisJobRouteName}' route."
            );
        }

        return Results.Accepted(location, response);
    }

    private static async Task<IResult> GetAnalysisJob(
        string id,
        GetAnalysisJobHandler handler,
        HttpContext httpContext
    )
    {
        if (!Guid.TryParse(id, out Guid guid) || guid == Guid.Empty)
        {
            return Results.ValidationProblem(
                new Dictionary<string, string[]>
                {
                    ["id"] =
                    [
                        "A valid, non-empty analysis job ID is required."
                    ]
                }
            );
        }

        GetAnalysisJobQuery query = new(
            new AnalysisJobId(guid)
        );

        Result<AnalysisJob> result = await handler.HandleAsync(
            query,
            httpContext.RequestAborted
        );

        if (result.IsFailure)
        {
            return MapApplicationError(result.Error);
        }

        return Results.Ok(
            AnalysisJobResponse.FromDomain(result.Value)
        );
    }

    private static IResult MapApplicationError(ApplicationError error)
    {
        return error.Code switch
        {
            "Device.NotFound" => Results.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Device not found",
                detail: error.Description,
                extensions: CreateErrorExtensions(error)
            ),

            "AnalysisJob.NotFound" => Results.Problem(
                statusCode: StatusCodes.Status404NotFound,
                title: "Analysis job not found",
                detail: error.Description,
                extensions: CreateErrorExtensions(error)
            ),

            _ => throw new InvalidOperationException(
                $"Unsupported application error: {error.Code}"
            )
        };
    }

    private static Dictionary<string, object?> CreateErrorExtensions(
        ApplicationError error
    )
    {
        return new Dictionary<string, object?>
        {
            ["code"] = error.Code
        };
    }
}
