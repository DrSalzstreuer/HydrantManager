using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HydrantManager.Infrastructure.Persistence.Migrations.Yggdrasil;

/// <inheritdoc />
public partial class _20261130053924_EnableYggdrasilTemporalTables : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: DatabaseSchemas.History);

        migrationBuilder.AlterTable(
            name: "RouteStops",
            schema: "maintenance")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "RouteStops")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "history")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "ValidTo")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "ValidFrom");

        migrationBuilder.AlterTable(
            name: "RouteAssignments",
            schema: "maintenance")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "RouteAssignments")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "history")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "ValidTo")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "ValidFrom");

        migrationBuilder.AlterTable(
            name: "MaintenanceRoutes",
            schema: "maintenance")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "MaintenanceRoutes")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "history")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "ValidTo")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "ValidFrom");

        migrationBuilder.AlterTable(
            name: "MaintenancePlans",
            schema: "maintenance")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "MaintenancePlans")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "history")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "ValidTo")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "ValidFrom");

        migrationBuilder.AlterTable(
            name: "InspectionReports",
            schema: "inspections")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "InspectionReports")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "history")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "ValidTo")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "ValidFrom");

        migrationBuilder.AlterTable(
            name: "InspectionPhotos",
            schema: "inspections")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "InspectionPhotos")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "history")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "ValidTo")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "ValidFrom");

        migrationBuilder.AlterTable(
            name: "InspectionAnswers",
            schema: "inspections")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "InspectionAnswers")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "history")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "ValidTo")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "ValidFrom");

        migrationBuilder.AlterTable(
            name: "Hydrants",
            schema: "hydrants")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "Hydrants")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "history")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "ValidTo")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "ValidFrom");

        migrationBuilder.AlterTable(
            name: "ChecklistTemplates",
            schema: "maintenance")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "ChecklistTemplates")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "history")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "ValidTo")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "ValidFrom");

        migrationBuilder.AlterTable(
            name: "ChecklistTemplateItems",
            schema: "maintenance")
            .Annotation("SqlServer:IsTemporal", true)
            .Annotation("SqlServer:TemporalHistoryTableName", "ChecklistTemplateItems")
            .Annotation("SqlServer:TemporalHistoryTableSchema", "history")
            .Annotation("SqlServer:TemporalPeriodEndColumnName", "ValidTo")
            .Annotation("SqlServer:TemporalPeriodStartColumnName", "ValidFrom");

        migrationBuilder.AddColumn<DateTime>(
            name: "ValidFrom",
            schema: "maintenance",
            table: "RouteStops",
            type: "datetime2",
            nullable: false,
            defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified))
            .Annotation("SqlServer:TemporalIsPeriodStartColumn", true);

        migrationBuilder.AddColumn<DateTime>(
            name: "ValidTo",
            schema: "maintenance",
            table: "RouteStops",
            type: "datetime2",
            nullable: false,
            defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified))
            .Annotation("SqlServer:TemporalIsPeriodEndColumn", true);

        migrationBuilder.AddColumn<DateTime>(
            name: "ValidFrom",
            schema: "maintenance",
            table: "RouteAssignments",
            type: "datetime2",
            nullable: false,
            defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified))
            .Annotation("SqlServer:TemporalIsPeriodStartColumn", true);

        migrationBuilder.AddColumn<DateTime>(
            name: "ValidTo",
            schema: "maintenance",
            table: "RouteAssignments",
            type: "datetime2",
            nullable: false,
            defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified))
            .Annotation("SqlServer:TemporalIsPeriodEndColumn", true);

        migrationBuilder.AddColumn<DateTime>(
            name: "ValidFrom",
            schema: "maintenance",
            table: "MaintenanceRoutes",
            type: "datetime2",
            nullable: false,
            defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified))
            .Annotation("SqlServer:TemporalIsPeriodStartColumn", true);

        migrationBuilder.AddColumn<DateTime>(
            name: "ValidTo",
            schema: "maintenance",
            table: "MaintenanceRoutes",
            type: "datetime2",
            nullable: false,
            defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified))
            .Annotation("SqlServer:TemporalIsPeriodEndColumn", true);

        migrationBuilder.AddColumn<DateTime>(
            name: "ValidFrom",
            schema: "maintenance",
            table: "MaintenancePlans",
            type: "datetime2",
            nullable: false,
            defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified))
            .Annotation("SqlServer:TemporalIsPeriodStartColumn", true);

        migrationBuilder.AddColumn<DateTime>(
            name: "ValidTo",
            schema: "maintenance",
            table: "MaintenancePlans",
            type: "datetime2",
            nullable: false,
            defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified))
            .Annotation("SqlServer:TemporalIsPeriodEndColumn", true);

        migrationBuilder.AddColumn<DateTime>(
            name: "ValidFrom",
            schema: "inspections",
            table: "InspectionReports",
            type: "datetime2",
            nullable: false,
            defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified))
            .Annotation("SqlServer:TemporalIsPeriodStartColumn", true);

        migrationBuilder.AddColumn<DateTime>(
            name: "ValidTo",
            schema: "inspections",
            table: "InspectionReports",
            type: "datetime2",
            nullable: false,
            defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified))
            .Annotation("SqlServer:TemporalIsPeriodEndColumn", true);

        migrationBuilder.AddColumn<DateTime>(
            name: "ValidFrom",
            schema: "inspections",
            table: "InspectionPhotos",
            type: "datetime2",
            nullable: false,
            defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified))
            .Annotation("SqlServer:TemporalIsPeriodStartColumn", true);

        migrationBuilder.AddColumn<DateTime>(
            name: "ValidTo",
            schema: "inspections",
            table: "InspectionPhotos",
            type: "datetime2",
            nullable: false,
            defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified))
            .Annotation("SqlServer:TemporalIsPeriodEndColumn", true);

        migrationBuilder.AddColumn<DateTime>(
            name: "ValidFrom",
            schema: "inspections",
            table: "InspectionAnswers",
            type: "datetime2",
            nullable: false,
            defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified))
            .Annotation("SqlServer:TemporalIsPeriodStartColumn", true);

        migrationBuilder.AddColumn<DateTime>(
            name: "ValidTo",
            schema: "inspections",
            table: "InspectionAnswers",
            type: "datetime2",
            nullable: false,
            defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified))
            .Annotation("SqlServer:TemporalIsPeriodEndColumn", true);

        migrationBuilder.AddColumn<DateTime>(
            name: "ValidFrom",
            schema: "hydrants",
            table: "Hydrants",
            type: "datetime2",
            nullable: false,
            defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified))
            .Annotation("SqlServer:TemporalIsPeriodStartColumn", true);

        migrationBuilder.AddColumn<DateTime>(
            name: "ValidTo",
            schema: "hydrants",
            table: "Hydrants",
            type: "datetime2",
            nullable: false,
            defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified))
            .Annotation("SqlServer:TemporalIsPeriodEndColumn", true);

        migrationBuilder.AddColumn<DateTime>(
            name: "ValidFrom",
            schema: "maintenance",
            table: "ChecklistTemplates",
            type: "datetime2",
            nullable: false,
            defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified))
            .Annotation("SqlServer:TemporalIsPeriodStartColumn", true);

        migrationBuilder.AddColumn<DateTime>(
            name: "ValidTo",
            schema: "maintenance",
            table: "ChecklistTemplates",
            type: "datetime2",
            nullable: false,
            defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified))
            .Annotation("SqlServer:TemporalIsPeriodEndColumn", true);

        migrationBuilder.AddColumn<DateTime>(
            name: "ValidFrom",
            schema: "maintenance",
            table: "ChecklistTemplateItems",
            type: "datetime2",
            nullable: false,
            defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified))
            .Annotation("SqlServer:TemporalIsPeriodStartColumn", true);

        migrationBuilder.AddColumn<DateTime>(
            name: "ValidTo",
            schema: "maintenance",
            table: "ChecklistTemplateItems",
            type: "datetime2",
            nullable: false,
            defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified))
            .Annotation("SqlServer:TemporalIsPeriodEndColumn", true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "ValidFrom",
            schema: "maintenance",
            table: "RouteStops")
            .Annotation("SqlServer:TemporalIsPeriodStartColumn", true);

        migrationBuilder.DropColumn(
            name: "ValidTo",
            schema: "maintenance",
            table: "RouteStops")
            .Annotation("SqlServer:TemporalIsPeriodEndColumn", true);

        migrationBuilder.DropColumn(
            name: "ValidFrom",
            schema: "maintenance",
            table: "RouteAssignments")
            .Annotation("SqlServer:TemporalIsPeriodStartColumn", true);

        migrationBuilder.DropColumn(
            name: "ValidTo",
            schema: "maintenance",
            table: "RouteAssignments")
            .Annotation("SqlServer:TemporalIsPeriodEndColumn", true);

        migrationBuilder.DropColumn(
            name: "ValidFrom",
            schema: "maintenance",
            table: "MaintenanceRoutes")
            .Annotation("SqlServer:TemporalIsPeriodStartColumn", true);

        migrationBuilder.DropColumn(
            name: "ValidTo",
            schema: "maintenance",
            table: "MaintenanceRoutes")
            .Annotation("SqlServer:TemporalIsPeriodEndColumn", true);

        migrationBuilder.DropColumn(
            name: "ValidFrom",
            schema: "maintenance",
            table: "MaintenancePlans")
            .Annotation("SqlServer:TemporalIsPeriodStartColumn", true);

        migrationBuilder.DropColumn(
            name: "ValidTo",
            schema: "maintenance",
            table: "MaintenancePlans")
            .Annotation("SqlServer:TemporalIsPeriodEndColumn", true);

        migrationBuilder.DropColumn(
            name: "ValidFrom",
            schema: "inspections",
            table: "InspectionReports")
            .Annotation("SqlServer:TemporalIsPeriodStartColumn", true);

        migrationBuilder.DropColumn(
            name: "ValidTo",
            schema: "inspections",
            table: "InspectionReports")
            .Annotation("SqlServer:TemporalIsPeriodEndColumn", true);

        migrationBuilder.DropColumn(
            name: "ValidFrom",
            schema: "inspections",
            table: "InspectionPhotos")
            .Annotation("SqlServer:TemporalIsPeriodStartColumn", true);

        migrationBuilder.DropColumn(
            name: "ValidTo",
            schema: "inspections",
            table: "InspectionPhotos")
            .Annotation("SqlServer:TemporalIsPeriodEndColumn", true);

        migrationBuilder.DropColumn(
            name: "ValidFrom",
            schema: "inspections",
            table: "InspectionAnswers")
            .Annotation("SqlServer:TemporalIsPeriodStartColumn", true);

        migrationBuilder.DropColumn(
            name: "ValidTo",
            schema: "inspections",
            table: "InspectionAnswers")
            .Annotation("SqlServer:TemporalIsPeriodEndColumn", true);

        migrationBuilder.DropColumn(
            name: "ValidFrom",
            schema: "hydrants",
            table: "Hydrants")
            .Annotation("SqlServer:TemporalIsPeriodStartColumn", true);

        migrationBuilder.DropColumn(
            name: "ValidTo",
            schema: "hydrants",
            table: "Hydrants")
            .Annotation("SqlServer:TemporalIsPeriodEndColumn", true);

        migrationBuilder.DropColumn(
            name: "ValidFrom",
            schema: "maintenance",
            table: "ChecklistTemplates")
            .Annotation("SqlServer:TemporalIsPeriodStartColumn", true);

        migrationBuilder.DropColumn(
            name: "ValidTo",
            schema: "maintenance",
            table: "ChecklistTemplates")
            .Annotation("SqlServer:TemporalIsPeriodEndColumn", true);

        migrationBuilder.DropColumn(
            name: "ValidFrom",
            schema: "maintenance",
            table: "ChecklistTemplateItems")
            .Annotation("SqlServer:TemporalIsPeriodStartColumn", true);

        migrationBuilder.DropColumn(
            name: "ValidTo",
            schema: "maintenance",
            table: "ChecklistTemplateItems")
            .Annotation("SqlServer:TemporalIsPeriodEndColumn", true);

        migrationBuilder.AlterTable(
            name: "RouteStops",
            schema: "maintenance")
            .OldAnnotation("SqlServer:IsTemporal", true)
            .OldAnnotation("SqlServer:TemporalHistoryTableName", "RouteStops")
            .OldAnnotation("SqlServer:TemporalHistoryTableSchema", "history")
            .OldAnnotation("SqlServer:TemporalPeriodEndColumnName", "ValidTo")
            .OldAnnotation("SqlServer:TemporalPeriodStartColumnName", "ValidFrom");

        migrationBuilder.AlterTable(
            name: "RouteAssignments",
            schema: "maintenance")
            .OldAnnotation("SqlServer:IsTemporal", true)
            .OldAnnotation("SqlServer:TemporalHistoryTableName", "RouteAssignments")
            .OldAnnotation("SqlServer:TemporalHistoryTableSchema", "history")
            .OldAnnotation("SqlServer:TemporalPeriodEndColumnName", "ValidTo")
            .OldAnnotation("SqlServer:TemporalPeriodStartColumnName", "ValidFrom");

        migrationBuilder.AlterTable(
            name: "MaintenanceRoutes",
            schema: "maintenance")
            .OldAnnotation("SqlServer:IsTemporal", true)
            .OldAnnotation("SqlServer:TemporalHistoryTableName", "MaintenanceRoutes")
            .OldAnnotation("SqlServer:TemporalHistoryTableSchema", "history")
            .OldAnnotation("SqlServer:TemporalPeriodEndColumnName", "ValidTo")
            .OldAnnotation("SqlServer:TemporalPeriodStartColumnName", "ValidFrom");

        migrationBuilder.AlterTable(
            name: "MaintenancePlans",
            schema: "maintenance")
            .OldAnnotation("SqlServer:IsTemporal", true)
            .OldAnnotation("SqlServer:TemporalHistoryTableName", "MaintenancePlans")
            .OldAnnotation("SqlServer:TemporalHistoryTableSchema", "history")
            .OldAnnotation("SqlServer:TemporalPeriodEndColumnName", "ValidTo")
            .OldAnnotation("SqlServer:TemporalPeriodStartColumnName", "ValidFrom");

        migrationBuilder.AlterTable(
            name: "InspectionReports",
            schema: "inspections")
            .OldAnnotation("SqlServer:IsTemporal", true)
            .OldAnnotation("SqlServer:TemporalHistoryTableName", "InspectionReports")
            .OldAnnotation("SqlServer:TemporalHistoryTableSchema", "history")
            .OldAnnotation("SqlServer:TemporalPeriodEndColumnName", "ValidTo")
            .OldAnnotation("SqlServer:TemporalPeriodStartColumnName", "ValidFrom");

        migrationBuilder.AlterTable(
            name: "InspectionPhotos",
            schema: "inspections")
            .OldAnnotation("SqlServer:IsTemporal", true)
            .OldAnnotation("SqlServer:TemporalHistoryTableName", "InspectionPhotos")
            .OldAnnotation("SqlServer:TemporalHistoryTableSchema", "history")
            .OldAnnotation("SqlServer:TemporalPeriodEndColumnName", "ValidTo")
            .OldAnnotation("SqlServer:TemporalPeriodStartColumnName", "ValidFrom");

        migrationBuilder.AlterTable(
            name: "InspectionAnswers",
            schema: "inspections")
            .OldAnnotation("SqlServer:IsTemporal", true)
            .OldAnnotation("SqlServer:TemporalHistoryTableName", "InspectionAnswers")
            .OldAnnotation("SqlServer:TemporalHistoryTableSchema", "history")
            .OldAnnotation("SqlServer:TemporalPeriodEndColumnName", "ValidTo")
            .OldAnnotation("SqlServer:TemporalPeriodStartColumnName", "ValidFrom");

        migrationBuilder.AlterTable(
            name: "Hydrants",
            schema: "hydrants")
            .OldAnnotation("SqlServer:IsTemporal", true)
            .OldAnnotation("SqlServer:TemporalHistoryTableName", "Hydrants")
            .OldAnnotation("SqlServer:TemporalHistoryTableSchema", "history")
            .OldAnnotation("SqlServer:TemporalPeriodEndColumnName", "ValidTo")
            .OldAnnotation("SqlServer:TemporalPeriodStartColumnName", "ValidFrom");

        migrationBuilder.AlterTable(
            name: "ChecklistTemplates",
            schema: "maintenance")
            .OldAnnotation("SqlServer:IsTemporal", true)
            .OldAnnotation("SqlServer:TemporalHistoryTableName", "ChecklistTemplates")
            .OldAnnotation("SqlServer:TemporalHistoryTableSchema", "history")
            .OldAnnotation("SqlServer:TemporalPeriodEndColumnName", "ValidTo")
            .OldAnnotation("SqlServer:TemporalPeriodStartColumnName", "ValidFrom");

        migrationBuilder.AlterTable(
            name: "ChecklistTemplateItems",
            schema: "maintenance")
            .OldAnnotation("SqlServer:IsTemporal", true)
            .OldAnnotation("SqlServer:TemporalHistoryTableName", "ChecklistTemplateItems")
            .OldAnnotation("SqlServer:TemporalHistoryTableSchema", "history")
            .OldAnnotation("SqlServer:TemporalPeriodEndColumnName", "ValidTo")
            .OldAnnotation("SqlServer:TemporalPeriodStartColumnName", "ValidFrom");
    }
}
