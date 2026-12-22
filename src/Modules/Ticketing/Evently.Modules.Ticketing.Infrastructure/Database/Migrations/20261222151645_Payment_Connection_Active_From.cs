using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Evently.Modules.Ticketing.Infrastructure.Database.Migrations;

/// <inheritdoc />
public partial class Payment_Connection_Active_From : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTime>(
            name: "active_from_utc",
            schema: "ticketing",
            table: "payment_connections",
            type: "timestamp with time zone",
            nullable: true);

        // Connections in use before the waiting period existed stay in use, in the same order of preference.
        migrationBuilder.Sql(
            """
            UPDATE ticketing.payment_connections
            SET active_from_utc = changed_at_utc
            WHERE status = 1;
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "active_from_utc",
            schema: "ticketing",
            table: "payment_connections");
    }
}
