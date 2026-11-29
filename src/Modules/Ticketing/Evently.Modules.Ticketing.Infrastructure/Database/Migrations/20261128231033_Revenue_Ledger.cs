using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1861 // Prefer 'static readonly' fields over constant array arguments

namespace Evently.Modules.Ticketing.Infrastructure.Database.Migrations;

/// <inheritdoc />
public partial class Revenue_Ledger : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "revenue_ledger",
            schema: "ticketing",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                order_id = table.Column<Guid>(type: "uuid", nullable: false),
                order_item_id = table.Column<Guid>(type: "uuid", nullable: false),
                event_id = table.Column<Guid>(type: "uuid", nullable: false),
                ticket_type_id = table.Column<Guid>(type: "uuid", nullable: false),
                kind = table.Column<int>(type: "integer", nullable: false),
                source_id = table.Column<Guid>(type: "uuid", nullable: false),
                quantity = table.Column<decimal>(type: "numeric", nullable: false),
                gross = table.Column<decimal>(type: "numeric", nullable: false),
                fee = table.Column<decimal>(type: "numeric", nullable: false),
                net = table.Column<decimal>(type: "numeric", nullable: false),
                currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                occurred_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_revenue_ledger", x => x.id);
            });

        migrationBuilder.CreateIndex(
            name: "ix_revenue_ledger_order_id",
            schema: "ticketing",
            table: "revenue_ledger",
            column: "order_id");

        migrationBuilder.CreateIndex(
            name: "ix_revenue_ledger_organization_id_occurred_at_utc",
            schema: "ticketing",
            table: "revenue_ledger",
            columns: new[] { "organization_id", "occurred_at_utc" });

        migrationBuilder.CreateIndex(
            name: "ix_revenue_ledger_source_id_order_item_id",
            schema: "ticketing",
            table: "revenue_ledger",
            columns: new[] { "source_id", "order_item_id" },
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "revenue_ledger",
            schema: "ticketing");
    }
}
