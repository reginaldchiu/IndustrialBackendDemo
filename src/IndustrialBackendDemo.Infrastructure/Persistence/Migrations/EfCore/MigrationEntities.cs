namespace IndustrialBackendDemo.Infrastructure.Persistence.Migrations.EfCore;

internal sealed class DeviceMigrationEntity
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string SerialNumber { get; set; } = string.Empty;

    public short Status { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; }

    public DateTimeOffset UpdatedAtUtc { get; set; }

    public ICollection<AnalysisJobMigrationEntity> AnalysisJobs { get; set; } = [];
}

internal sealed class AnalysisJobMigrationEntity
{
    public Guid Id { get; set; }

    public Guid DeviceId { get; set; }

    public short Status { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; }

    public DateTimeOffset? StartedAtUtc { get; set; }

    public DateTimeOffset? CompletedAtUtc { get; set; }

    public string? FailureReason { get; set; }

    public DeviceMigrationEntity Device { get; set; } = null!;
}
