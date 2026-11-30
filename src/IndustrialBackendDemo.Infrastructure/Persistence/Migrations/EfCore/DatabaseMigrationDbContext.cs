using IndustrialBackendDemo.Infrastructure.Persistence.Migrations.EfCore;
using Microsoft.EntityFrameworkCore;

namespace IndustrialBackendDemo.Infrastructure.Persistence.Migrations;

public sealed class DatabaseMigrationDbContext(
    DbContextOptions<DatabaseMigrationDbContext> options
) : DbContext(options)
{
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        ConfigureDevice(modelBuilder);
        ConfigureAnalysisJob(modelBuilder);

        base.OnModelCreating(modelBuilder);
    }

    private static void ConfigureDevice(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<DeviceMigrationEntity>(entity =>
        {
            entity.ToTable(
                "devices",
                table =>
                {
                    table.HasCheckConstraint(
                        "ck_devices_name",
                        "name !~ '^[[:space:]]*$'"
                    );

                    table.HasCheckConstraint(
                        "ck_devices_serial_number",
                        "serial_number !~ '^[[:space:]]*$'"
                    );

                    table.HasCheckConstraint(
                        "ck_devices_status",
                        "status IN (0, 1, 2, 3)"
                    );
                }
            );

            entity.HasKey(x => x.Id)
                .HasName("pk_devices");

            entity.Property(x => x.Id)
                .HasColumnName("id")
                .HasColumnType("uuid")
                .ValueGeneratedNever();

            entity.Property(x => x.Name)
                .HasColumnName("name")
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(x => x.SerialNumber)
                .HasColumnName("serial_number")
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(x => x.Status)
                .HasColumnName("status")
                .HasColumnType("smallint")
                .IsRequired();

            entity.Property(x => x.CreatedAtUtc)
                .HasColumnName("created_at_utc")
                .HasColumnType("timestamp with time zone")
                .IsRequired();

            entity.Property(x => x.UpdatedAtUtc)
                .HasColumnName("updated_at_utc")
                .HasColumnType("timestamp with time zone")
                .IsRequired();

            entity.HasIndex(x => x.SerialNumber)
                .IsUnique()
                .HasDatabaseName("ux_devices_serial_number");
        });
    }

    private static void ConfigureAnalysisJob(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<AnalysisJobMigrationEntity>(entity =>
        {
            entity.ToTable(
                "analysis_jobs",
                table =>
                {
                    table.HasCheckConstraint(
                        "ck_analysis_jobs_status",
                        "status IN (0, 1, 2, 3)"
                    );

                    table.HasCheckConstraint(
                        "ck_analysis_jobs_lifecycle",
                        """
                        (
                            status = 0
                            AND started_at_utc IS NULL
                            AND completed_at_utc IS NULL
                            AND failure_reason IS NULL
                        )
                        OR
                        (
                            status = 1
                            AND started_at_utc IS NOT NULL
                            AND completed_at_utc IS NULL
                            AND failure_reason IS NULL
                        )
                        OR
                        (
                            status = 2
                            AND started_at_utc IS NOT NULL
                            AND completed_at_utc IS NOT NULL
                            AND failure_reason IS NULL
                        )
                        OR
                        (
                            status = 3
                            AND started_at_utc IS NOT NULL
                            AND completed_at_utc IS NOT NULL
                            AND failure_reason IS NOT NULL
                            AND failure_reason !~ '^[[:space:]]*$'
                        )
                        """
                    );
                }
            );

            entity.HasKey(x => x.Id)
                .HasName("pk_analysis_jobs");

            entity.Property(x => x.Id)
                .HasColumnName("id")
                .HasColumnType("uuid")
                .ValueGeneratedNever();

            entity.Property(x => x.DeviceId)
                .HasColumnName("device_id")
                .HasColumnType("uuid")
                .IsRequired();

            entity.Property(x => x.Status)
                .HasColumnName("status")
                .HasColumnType("smallint")
                .IsRequired();

            entity.Property(x => x.CreatedAtUtc)
                .HasColumnName("created_at_utc")
                .HasColumnType("timestamp with time zone")
                .IsRequired();

            entity.Property(x => x.StartedAtUtc)
                .HasColumnName("started_at_utc")
                .HasColumnType("timestamp with time zone");

            entity.Property(x => x.CompletedAtUtc)
                .HasColumnName("completed_at_utc")
                .HasColumnType("timestamp with time zone");

            entity.Property(x => x.FailureReason)
                .HasColumnName("failure_reason")
                .HasColumnType("text");

            entity.HasOne(x => x.Device)
                .WithMany(x => x.AnalysisJobs)
                .HasForeignKey(x => x.DeviceId)
                .OnDelete(DeleteBehavior.Restrict)
                .HasConstraintName("fk_analysis_jobs_devices");

            entity.HasIndex(x => new
            {
                x.DeviceId,
                x.CreatedAtUtc
            })
                .HasDatabaseName(
                    "ix_analysis_jobs_device_id_created_at_utc"
                );

            entity.HasIndex(x => new
            {
                x.Status,
                x.CreatedAtUtc
            })
                .HasDatabaseName(
                    "ix_analysis_jobs_status_created_at_utc"
                );
        });
    }
}
