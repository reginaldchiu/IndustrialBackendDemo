using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IndustrialBackendDemo.Infrastructure.Persistence.Migrations.EfCore
{
    /// <inheritdoc />
    public partial class InitialCreate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "devices",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    serial_number = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    status = table.Column<short>(type: "smallint", nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_devices", x => x.id);
                    table.CheckConstraint("ck_devices_name", "name !~ '^[[:space:]]*$'");
                    table.CheckConstraint("ck_devices_serial_number", "serial_number !~ '^[[:space:]]*$'");
                    table.CheckConstraint("ck_devices_status", "status IN (0, 1, 2, 3)");
                });

            migrationBuilder.CreateTable(
                name: "analysis_jobs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    device_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<short>(type: "smallint", nullable: false),
                    created_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    started_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    completed_at_utc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    failure_reason = table.Column<string>(type: "text", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_analysis_jobs", x => x.id);
                    table.CheckConstraint("ck_analysis_jobs_lifecycle", "(\n    status = 0\n    AND started_at_utc IS NULL\n    AND completed_at_utc IS NULL\n    AND failure_reason IS NULL\n)\nOR\n(\n    status = 1\n    AND started_at_utc IS NOT NULL\n    AND completed_at_utc IS NULL\n    AND failure_reason IS NULL\n)\nOR\n(\n    status = 2\n    AND started_at_utc IS NOT NULL\n    AND completed_at_utc IS NOT NULL\n    AND failure_reason IS NULL\n)\nOR\n(\n    status = 3\n    AND started_at_utc IS NOT NULL\n    AND completed_at_utc IS NOT NULL\n    AND failure_reason IS NOT NULL\n    AND failure_reason !~ '^[[:space:]]*$'\n)");
                    table.CheckConstraint("ck_analysis_jobs_status", "status IN (0, 1, 2, 3)");
                    table.ForeignKey(
                        name: "fk_analysis_jobs_devices",
                        column: x => x.device_id,
                        principalTable: "devices",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_analysis_jobs_device_id_created_at_utc",
                table: "analysis_jobs",
                columns: new[] { "device_id", "created_at_utc" });

            migrationBuilder.CreateIndex(
                name: "ix_analysis_jobs_status_created_at_utc",
                table: "analysis_jobs",
                columns: new[] { "status", "created_at_utc" });

            migrationBuilder.CreateIndex(
                name: "ux_devices_serial_number",
                table: "devices",
                column: "serial_number",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "analysis_jobs");

            migrationBuilder.DropTable(
                name: "devices");
        }
    }
}
