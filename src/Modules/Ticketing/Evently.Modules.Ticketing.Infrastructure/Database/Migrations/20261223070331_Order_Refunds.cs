using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1861 // Constant arrays as arguments: generated migration code, runs once.

namespace Evently.Modules.Ticketing.Infrastructure.Database.Migrations;

/// <inheritdoc />
public partial class Order_Refunds : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<DateTime>(
            name: "used_at_utc",
            schema: "ticketing",
            table: "tickets",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "dispute_open",
            schema: "ticketing",
            table: "payments",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.AddColumn<DateTime>(
            name: "promised_start_utc",
            schema: "ticketing",
            table: "events",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "refund_policy",
            schema: "ticketing",
            table: "events",
            type: "integer",
            nullable: false,
            defaultValue: 4);

        migrationBuilder.AddColumn<DateTime>(
            name: "refund_window_until_utc",
            schema: "ticketing",
            table: "events",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "rescheduled_at_utc",
            schema: "ticketing",
            table: "events",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.CreateTable(
            name: "order_refunds",
            schema: "ticketing",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                order_id = table.Column<Guid>(type: "uuid", nullable: false),
                organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                customer_id = table.Column<Guid>(type: "uuid", nullable: false),
                origin = table.Column<int>(type: "integer", nullable: false),
                status = table.Column<int>(type: "integer", nullable: false),
                amount = table.Column<decimal>(type: "numeric", nullable: false),
                currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                decided_by = table.Column<Guid>(type: "uuid", nullable: true),
                decided_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                decision_note = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                handed_over_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                completed_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_order_refunds", x => x.id);
                table.ForeignKey(
                    name: "fk_order_refunds_orders_order_id",
                    column: x => x.order_id,
                    principalSchema: "ticketing",
                    principalTable: "orders",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "order_refund_tickets",
            schema: "ticketing",
            columns: table => new
            {
                refund_id = table.Column<Guid>(type: "uuid", nullable: false),
                ticket_id = table.Column<Guid>(type: "uuid", nullable: false),
                order_item_id = table.Column<Guid>(type: "uuid", nullable: false),
                ticket_type_id = table.Column<Guid>(type: "uuid", nullable: false),
                amount = table.Column<decimal>(type: "numeric", nullable: false),
                returned = table.Column<bool>(type: "boolean", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_order_refund_tickets", x => new { x.refund_id, x.ticket_id });
                table.ForeignKey(
                    name: "fk_order_refund_tickets_order_refunds_refund_id",
                    column: x => x.refund_id,
                    principalSchema: "ticketing",
                    principalTable: "order_refunds",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
                table.ForeignKey(
                    name: "fk_order_refund_tickets_tickets_ticket_id",
                    column: x => x.ticket_id,
                    principalSchema: "ticketing",
                    principalTable: "tickets",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "ix_order_refund_tickets_returned_once",
            schema: "ticketing",
            table: "order_refund_tickets",
            column: "ticket_id",
            unique: true,
            filter: "returned");

        migrationBuilder.CreateIndex(
            name: "ix_order_refunds_open_request",
            schema: "ticketing",
            table: "order_refunds",
            column: "order_id",
            unique: true,
            filter: "status = 0");

        migrationBuilder.CreateIndex(
            name: "ix_order_refunds_order_id_created_at_utc",
            schema: "ticketing",
            table: "order_refunds",
            columns: new[] { "order_id", "created_at_utc" });

        migrationBuilder.CreateIndex(
            name: "ix_order_refunds_organization_id_status_created_at_utc",
            schema: "ticketing",
            table: "order_refunds",
            columns: new[] { "organization_id", "status", "created_at_utc" });
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "order_refund_tickets",
            schema: "ticketing");

        migrationBuilder.DropTable(
            name: "order_refunds",
            schema: "ticketing");

        migrationBuilder.DropColumn(
            name: "used_at_utc",
            schema: "ticketing",
            table: "tickets");

        migrationBuilder.DropColumn(
            name: "dispute_open",
            schema: "ticketing",
            table: "payments");

        migrationBuilder.DropColumn(
            name: "promised_start_utc",
            schema: "ticketing",
            table: "events");

        migrationBuilder.DropColumn(
            name: "refund_policy",
            schema: "ticketing",
            table: "events");

        migrationBuilder.DropColumn(
            name: "refund_window_until_utc",
            schema: "ticketing",
            table: "events");

        migrationBuilder.DropColumn(
            name: "rescheduled_at_utc",
            schema: "ticketing",
            table: "events");
    }
}
