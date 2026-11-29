using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1861 // Prefer 'static readonly' fields over constant array arguments

namespace Evently.Modules.Ticketing.Infrastructure.Database.Migrations;

/// <inheritdoc />
public partial class Ticket_Transfers : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "ticket_transfers",
            schema: "ticketing",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                ticket_id = table.Column<Guid>(type: "uuid", nullable: false),
                event_id = table.Column<Guid>(type: "uuid", nullable: false),
                from_customer_id = table.Column<Guid>(type: "uuid", nullable: false),
                recipient_email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: false),
                to_customer_id = table.Column<Guid>(type: "uuid", nullable: true),
                message = table.Column<string>(type: "character varying(280)", maxLength: 280, nullable: true),
                status = table.Column<int>(type: "integer", nullable: false),
                created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                expires_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                completed_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_ticket_transfers", x => x.id);
            });

        migrationBuilder.CreateIndex(
            name: "ix_ticket_transfers_from_customer_id_created_at_utc",
            schema: "ticketing",
            table: "ticket_transfers",
            columns: new[] { "from_customer_id", "created_at_utc" });

        migrationBuilder.CreateIndex(
            name: "ix_ticket_transfers_recipient_email_status",
            schema: "ticketing",
            table: "ticket_transfers",
            columns: new[] { "recipient_email", "status" });

        migrationBuilder.CreateIndex(
            name: "ix_ticket_transfers_status_expires_at_utc",
            schema: "ticketing",
            table: "ticket_transfers",
            columns: new[] { "status", "expires_at_utc" });

        migrationBuilder.CreateIndex(
            name: "ix_ticket_transfers_ticket_id",
            schema: "ticketing",
            table: "ticket_transfers",
            column: "ticket_id",
            unique: true,
            filter: "status = 0");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "ticket_transfers",
            schema: "ticketing");
    }
}
