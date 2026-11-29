using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace HydrantManager.Infrastructure.Persistence.Migrations.Hugin;

/// <inheritdoc />
public partial class _20261129220709_InitialHugin : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "mail");

        migrationBuilder.CreateTable(
            name: "EmailOutboxMessages",
            schema: "mail",
            columns: table => new
            {
                Id = table.Column<Guid>(type: "uniqueidentifier", nullable: false),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: false),
                RecipientEmail = table.Column<string>(type: "nvarchar(320)", maxLength: 320, nullable: false),
                Subject = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: false),
                BodyHtml = table.Column<string>(type: "nvarchar(max)", nullable: false),
                Status = table.Column<string>(type: "nvarchar(32)", maxLength: 32, nullable: false),
                AttemptCount = table.Column<int>(type: "int", nullable: false),
                SentAtUtc = table.Column<DateTimeOffset>(type: "datetimeoffset", nullable: true),
                LastError = table.Column<string>(type: "nvarchar(2000)", maxLength: 2000, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_EmailOutboxMessages", x => x.Id);
            });

        migrationBuilder.CreateIndex(
            name: "IX_EmailOutboxMessages_Status_CreatedAtUtc",
            schema: "mail",
            table: "EmailOutboxMessages",
            columns: new[] { "Status", "CreatedAtUtc" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "EmailOutboxMessages",
            schema: "mail");
    }
}
