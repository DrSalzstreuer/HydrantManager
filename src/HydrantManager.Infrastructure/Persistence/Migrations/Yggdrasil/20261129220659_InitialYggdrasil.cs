using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HydrantManager.Infrastructure.Persistence.Migrations.Yggdrasil;

/// <inheritdoc />
public partial class _20261129220659_InitialYggdrasil : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "maintenance");

        migrationBuilder.EnsureSchema(
            name: "hydrants");

        migrationBuilder.EnsureSchema(
            name: "inspections");

        migrationBuilder.CreateTable(
            name: "ChecklistTemplates",
            schema: "maintenance",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                Version = table.Column<int>(type: "int", nullable: false),
                IsActive = table.Column<bool>(type: "bit", nullable: false),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                CreatedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                UpdatedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ChecklistTemplates", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Hydrants",
            schema: "hydrants",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Number = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                Type = table.Column<int>(type: "int", nullable: false),
                Status = table.Column<int>(type: "int", nullable: false),
                NominalDiameterMm = table.Column<int>(type: "int", nullable: true),
                FlowRateLitersPerMin = table.Column<int>(type: "int", nullable: true),
                Street = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                LocationHint = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                Notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                LastInspectedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                Latitude = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: false),
                Longitude = table.Column<decimal>(type: "decimal(9,6)", precision: 9, scale: 6, nullable: false),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                CreatedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                UpdatedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Hydrants", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "ChecklistTemplateItems",
            schema: "maintenance",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ChecklistTemplateId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                ItemType = table.Column<int>(type: "int", nullable: false),
                IsRequired = table.Column<bool>(type: "bit", nullable: false),
                SortOrder = table.Column<int>(type: "int", nullable: false),
                ExpectedRangeHint = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: true),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                CreatedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                UpdatedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_ChecklistTemplateItems", x => x.Id);
                table.ForeignKey(
                    name: "FK_ChecklistTemplateItems_ChecklistTemplates_ChecklistTemplateId",
                    column: x => x.ChecklistTemplateId,
                    principalSchema: "maintenance",
                    principalTable: "ChecklistTemplates",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "MaintenancePlans",
            schema: "maintenance",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                Year = table.Column<int>(type: "int", nullable: false),
                ChecklistTemplateId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ScheduledStartDate = table.Column<DateOnly>(type: "date", nullable: false),
                ScheduledEndDate = table.Column<DateOnly>(type: "date", nullable: false),
                IsActive = table.Column<bool>(type: "bit", nullable: false),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                CreatedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                UpdatedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_MaintenancePlans", x => x.Id);
                table.ForeignKey(
                    name: "FK_MaintenancePlans_ChecklistTemplates_ChecklistTemplateId",
                    column: x => x.ChecklistTemplateId,
                    principalSchema: "maintenance",
                    principalTable: "ChecklistTemplates",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "InspectionReports",
            schema: "inspections",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                HydrantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ChecklistTemplateId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                MaintenanceRouteId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                InspectorUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Status = table.Column<int>(type: "int", nullable: false),
                ResultingHydrantStatus = table.Column<int>(type: "int", nullable: true),
                StartedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                CompletedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                SubmittedToAuthorityAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                SummaryNotes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                CreatedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                UpdatedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_InspectionReports", x => x.Id);
                table.ForeignKey(
                    name: "FK_InspectionReports_ChecklistTemplates_ChecklistTemplateId",
                    column: x => x.ChecklistTemplateId,
                    principalSchema: "maintenance",
                    principalTable: "ChecklistTemplates",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_InspectionReports_Hydrants_HydrantId",
                    column: x => x.HydrantId,
                    principalSchema: "hydrants",
                    principalTable: "Hydrants",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "MaintenanceRoutes",
            schema: "maintenance",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                MaintenancePlanId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Name = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                ScheduledDate = table.Column<DateOnly>(type: "date", nullable: false),
                Status = table.Column<int>(type: "int", nullable: false),
                Notes = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                CreatedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                UpdatedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                RowVersion = table.Column<byte[]>(type: "rowversion", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_MaintenanceRoutes", x => x.Id);
                table.ForeignKey(
                    name: "FK_MaintenanceRoutes_MaintenancePlans_MaintenancePlanId",
                    column: x => x.MaintenancePlanId,
                    principalSchema: "maintenance",
                    principalTable: "MaintenancePlans",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "InspectionAnswers",
            schema: "inspections",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                InspectionReportId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                ChecklistTemplateItemId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                Status = table.Column<int>(type: "int", nullable: false),
                Value = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                Notes = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                CreatedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                UpdatedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_InspectionAnswers", x => x.Id);
                table.ForeignKey(
                    name: "FK_InspectionAnswers_InspectionReports_InspectionReportId",
                    column: x => x.InspectionReportId,
                    principalSchema: "inspections",
                    principalTable: "InspectionReports",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "InspectionPhotos",
            schema: "inspections",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                InspectionReportId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                StorageKey = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: false),
                OriginalFileName = table.Column<string>(type: "nvarchar(260)", maxLength: 260, nullable: false),
                ContentType = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                FileSizeBytes = table.Column<long>(type: "bigint", nullable: false),
                Caption = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                CapturedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                CreatedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                UpdatedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_InspectionPhotos", x => x.Id);
                table.ForeignKey(
                    name: "FK_InspectionPhotos_InspectionReports_InspectionReportId",
                    column: x => x.InspectionReportId,
                    principalSchema: "inspections",
                    principalTable: "InspectionReports",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "RouteAssignments",
            schema: "maintenance",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                MaintenanceRouteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                UserId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                AssignedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                CreatedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                UpdatedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_RouteAssignments", x => x.Id);
                table.ForeignKey(
                    name: "FK_RouteAssignments_MaintenanceRoutes_MaintenanceRouteId",
                    column: x => x.MaintenanceRouteId,
                    principalSchema: "maintenance",
                    principalTable: "MaintenanceRoutes",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "RouteStops",
            schema: "maintenance",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                MaintenanceRouteId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                HydrantId = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                SortOrder = table.Column<int>(type: "int", nullable: false),
                Status = table.Column<int>(type: "int", nullable: false),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                CreatedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                UpdatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                UpdatedBy = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_RouteStops", x => x.Id);
                table.ForeignKey(
                    name: "FK_RouteStops_Hydrants_HydrantId",
                    column: x => x.HydrantId,
                    principalSchema: "hydrants",
                    principalTable: "Hydrants",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_RouteStops_MaintenanceRoutes_MaintenanceRouteId",
                    column: x => x.MaintenanceRouteId,
                    principalSchema: "maintenance",
                    principalTable: "MaintenanceRoutes",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_ChecklistTemplateItems_ChecklistTemplateId",
            schema: "maintenance",
            table: "ChecklistTemplateItems",
            column: "ChecklistTemplateId");

        migrationBuilder.CreateIndex(
            name: "IX_Hydrants_Number",
            schema: "hydrants",
            table: "Hydrants",
            column: "Number",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_InspectionAnswers_InspectionReportId",
            schema: "inspections",
            table: "InspectionAnswers",
            column: "InspectionReportId");

        migrationBuilder.CreateIndex(
            name: "IX_InspectionPhotos_InspectionReportId",
            schema: "inspections",
            table: "InspectionPhotos",
            column: "InspectionReportId");

        migrationBuilder.CreateIndex(
            name: "IX_InspectionReports_ChecklistTemplateId",
            schema: "inspections",
            table: "InspectionReports",
            column: "ChecklistTemplateId");

        migrationBuilder.CreateIndex(
            name: "IX_InspectionReports_HydrantId",
            schema: "inspections",
            table: "InspectionReports",
            column: "HydrantId");

        migrationBuilder.CreateIndex(
            name: "IX_MaintenancePlans_ChecklistTemplateId",
            schema: "maintenance",
            table: "MaintenancePlans",
            column: "ChecklistTemplateId");

        migrationBuilder.CreateIndex(
            name: "IX_MaintenanceRoutes_MaintenancePlanId",
            schema: "maintenance",
            table: "MaintenanceRoutes",
            column: "MaintenancePlanId");

        migrationBuilder.CreateIndex(
            name: "IX_RouteAssignments_MaintenanceRouteId_UserId",
            schema: "maintenance",
            table: "RouteAssignments",
            columns: new[] { "MaintenanceRouteId", "UserId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_RouteStops_HydrantId",
            schema: "maintenance",
            table: "RouteStops",
            column: "HydrantId");

        migrationBuilder.CreateIndex(
            name: "IX_RouteStops_MaintenanceRouteId_HydrantId",
            schema: "maintenance",
            table: "RouteStops",
            columns: new[] { "MaintenanceRouteId", "HydrantId" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ChecklistTemplateItems",
            schema: "maintenance");

        migrationBuilder.DropTable(
            name: "InspectionAnswers",
            schema: "inspections");

        migrationBuilder.DropTable(
            name: "InspectionPhotos",
            schema: "inspections");

        migrationBuilder.DropTable(
            name: "RouteAssignments",
            schema: "maintenance");

        migrationBuilder.DropTable(
            name: "RouteStops",
            schema: "maintenance");

        migrationBuilder.DropTable(
            name: "InspectionReports",
            schema: "inspections");

        migrationBuilder.DropTable(
            name: "MaintenanceRoutes",
            schema: "maintenance");

        migrationBuilder.DropTable(
            name: "Hydrants",
            schema: "hydrants");

        migrationBuilder.DropTable(
            name: "MaintenancePlans",
            schema: "maintenance");

        migrationBuilder.DropTable(
            name: "ChecklistTemplates",
            schema: "maintenance");
    }
}
