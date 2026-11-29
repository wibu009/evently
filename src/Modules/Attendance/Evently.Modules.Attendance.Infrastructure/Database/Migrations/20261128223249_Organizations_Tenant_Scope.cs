using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1861 // Prefer 'static readonly' fields over constant array arguments

namespace Evently.Modules.Attendance.Infrastructure.Database.Migrations;

/// <inheritdoc />
public partial class Organizations_Tenant_Scope : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<Guid>(
            name: "organization_id",
            schema: "attendance",
            table: "events",
            type: "uuid",
            nullable: false,
            defaultValue: Guid.Empty);

        migrationBuilder.CreateTable(
            name: "organization_members",
            schema: "attendance",
            columns: table => new
            {
                organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                user_id = table.Column<Guid>(type: "uuid", nullable: false),
                role = table.Column<int>(type: "integer", nullable: false),
                is_member = table.Column<bool>(type: "boolean", nullable: false),
                changed_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_organization_members", x => new { x.user_id, x.organization_id });
            });

        migrationBuilder.CreateIndex(
            name: "ix_events_organization_id",
            schema: "attendance",
            table: "events",
            column: "organization_id");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "organization_members",
            schema: "attendance");

        migrationBuilder.DropIndex(
            name: "ix_events_organization_id",
            schema: "attendance",
            table: "events");

        migrationBuilder.DropColumn(
            name: "organization_id",
            schema: "attendance",
            table: "events");
    }
}
