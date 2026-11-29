using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1861 // Prefer 'static readonly' fields over constant array arguments

namespace Evently.Modules.Events.Infrastructure.Database.Migrations;

/// <inheritdoc />
public partial class Organization_Status_And_Audit_Log : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTime>(
            name: "status_changed_at_utc",
            schema: "events",
            table: "organizations",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "status_reason",
            schema: "events",
            table: "organizations",
            type: "text",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "audit_log",
            schema: "events",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                organization_id = table.Column<Guid>(type: "uuid", nullable: true),
                actor_id = table.Column<Guid>(type: "uuid", nullable: false),
                action = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                target_id = table.Column<Guid>(type: "uuid", nullable: true),
                outcome = table.Column<int>(type: "integer", nullable: false),
                detail = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                occurred_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_audit_log", x => x.id);
            });

        migrationBuilder.CreateIndex(
            name: "ix_audit_log_organization_id_occurred_at_utc",
            schema: "events",
            table: "audit_log",
            columns: new[] { "organization_id", "occurred_at_utc" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "audit_log",
            schema: "events");

        migrationBuilder.DropColumn(
            name: "status_changed_at_utc",
            schema: "events",
            table: "organizations");

        migrationBuilder.DropColumn(
            name: "status_reason",
            schema: "events",
            table: "organizations");
    }
}
