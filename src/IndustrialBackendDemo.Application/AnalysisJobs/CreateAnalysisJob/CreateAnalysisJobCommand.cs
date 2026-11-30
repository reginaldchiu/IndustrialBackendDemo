using IndustrialBackendDemo.Domain.Devices;

namespace IndustrialBackendDemo.Application.AnalysisJobs.CreateAnalysisJob;

public sealed record CreateAnalysisJobCommand(DeviceId DeviceId);
