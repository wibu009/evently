using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Evently.Modules.Payments.Infrastructure.Database.Migrations;

/// <inheritdoc />
public partial class Connection_Active_From : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTime>(
            name: "active_from_utc",
            schema: "payments",
            table: "payment_connections",
            type: "timestamp with time zone",
            nullable: true);

        // Connections in use before the waiting period existed stay in use, in the same order of preference.
        migrationBuilder.Sql(
            """
            UPDATE payments.payment_connections
            SET active_from_utc = last_verified_at_utc
            WHERE last_verified_at_utc IS NOT NULL;
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "active_from_utc",
            schema: "payments",
            table: "payment_connections");
    }
}
