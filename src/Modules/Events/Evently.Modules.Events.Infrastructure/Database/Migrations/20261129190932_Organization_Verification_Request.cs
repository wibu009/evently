using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Evently.Modules.Events.Infrastructure.Database.Migrations;

/// <inheritdoc />
public partial class Organization_Verification_Request : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "verification_request_note",
            schema: "events",
            table: "organizations",
            type: "text",
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "verification_requested_at_utc",
            schema: "events",
            table: "organizations",
            type: "timestamp with time zone",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "verification_request_note",
            schema: "events",
            table: "organizations");

        migrationBuilder.DropColumn(
            name: "verification_requested_at_utc",
            schema: "events",
            table: "organizations");
    }
}
