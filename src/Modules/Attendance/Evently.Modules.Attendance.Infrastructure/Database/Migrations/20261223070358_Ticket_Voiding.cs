using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Evently.Modules.Attendance.Infrastructure.Database.Migrations;

/// <inheritdoc />
public partial class Ticket_Voiding : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "ix_tickets_attendee_id",
            schema: "attendance",
            table: "tickets");

        migrationBuilder.DropIndex(
            name: "ix_tickets_event_id",
            schema: "attendance",
            table: "tickets");

        migrationBuilder.AddColumn<DateTime>(
            name: "voided_at_utc",
            schema: "attendance",
            table: "tickets",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.CreateIndex(
            name: "ix_tickets_attendee_id",
            schema: "attendance",
            table: "tickets",
            column: "attendee_id");

        migrationBuilder.CreateIndex(
            name: "ix_tickets_event_id",
            schema: "attendance",
            table: "tickets",
            column: "event_id");

        // The unique indexes above refused every ticket after the first one of an event or an attendee. Their messages are
        // still in the inbox: let them run again.
        migrationBuilder.Sql(
            """
            UPDATE attendance.inbox_messages
            SET processed_on_utc = NULL, next_attempt_on_utc = NULL, attempts = 0, error = NULL
            WHERE type = 'TicketIssuedIntegrationEvent'
              AND (error LIKE '%ix_tickets_attendee_id%' OR error LIKE '%ix_tickets_event_id%');
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "ix_tickets_attendee_id",
            schema: "attendance",
            table: "tickets");

        migrationBuilder.DropIndex(
            name: "ix_tickets_event_id",
            schema: "attendance",
            table: "tickets");

        migrationBuilder.DropColumn(
            name: "voided_at_utc",
            schema: "attendance",
            table: "tickets");

        migrationBuilder.CreateIndex(
            name: "ix_tickets_attendee_id",
            schema: "attendance",
            table: "tickets",
            column: "attendee_id",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_tickets_event_id",
            schema: "attendance",
            table: "tickets",
            column: "event_id",
            unique: true);
    }
}
