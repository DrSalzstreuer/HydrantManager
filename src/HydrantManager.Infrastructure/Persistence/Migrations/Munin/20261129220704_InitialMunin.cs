using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HydrantManager.Infrastructure.Persistence.Migrations.Munin;

/// <inheritdoc />
public partial class _20261129220704_InitialMunin : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "audit");

        migrationBuilder.CreateTable(
            name: "AuditLogEntries",
            schema: "audit",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                OccurredAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                ActorUserId = table.Column<Guid>(type: "uniqueidentifier", nullable: true),
                ActorUserName = table.Column<string>(type: "nvarchar(256)", maxLength: 256, nullable: true),
                EntityType = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                EntityId = table.Column<string>(type: "nvarchar(128)", maxLength: 128, nullable: false),
                Action = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: false),
                ChangedFieldsJson = table.Column<string>(type: "nvarchar(max)", nullable: true),
                TraceId = table.Column<string>(type: "nvarchar(64)", maxLength: 64, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_AuditLogEntries", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_AuditLogEntries_EntityType_EntityId",
            schema: "audit",
            table: "AuditLogEntries",
            columns: new[] { "EntityType", "EntityId" });

        migrationBuilder.CreateIndex(
            name: "IX_AuditLogEntries_OccurredAtUtc",
            schema: "audit",
            table: "AuditLogEntries",
            column: "OccurredAtUtc");

        migrationBuilder.CreateIndex(
            name: "IX_AuditLogEntries_TraceId",
            schema: "audit",
            table: "AuditLogEntries",
            column: "TraceId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "AuditLogEntries",
            schema: "audit");
    }
}
