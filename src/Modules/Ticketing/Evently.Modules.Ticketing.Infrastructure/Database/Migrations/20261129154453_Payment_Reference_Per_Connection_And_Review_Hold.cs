using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1861 // Prefer 'static readonly' fields over constant array arguments

namespace Evently.Modules.Ticketing.Infrastructure.Database.Migrations;

/// <inheritdoc />
public partial class Payment_Reference_Per_Connection_And_Review_Hold : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "ix_payments_transaction_reference",
            schema: "ticketing",
            table: "payments");

        migrationBuilder.AddColumn<bool>(
            name: "sales_held_for_review",
            schema: "ticketing",
            table: "events",
            type: "boolean",
            nullable: false,
            defaultValue: false);

        migrationBuilder.CreateIndex(
            name: "ix_payments_payment_connection_id_transaction_reference",
            schema: "ticketing",
            table: "payments",
            columns: new[] { "payment_connection_id", "transaction_reference" },
            unique: true,
            filter: "transaction_reference IS NOT NULL")
            .Annotation("Npgsql:NullsDistinct", false);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropIndex(
            name: "ix_payments_payment_connection_id_transaction_reference",
            schema: "ticketing",
            table: "payments");

        migrationBuilder.DropColumn(
            name: "sales_held_for_review",
            schema: "ticketing",
            table: "events");

        migrationBuilder.CreateIndex(
            name: "ix_payments_transaction_reference",
            schema: "ticketing",
            table: "payments",
            column: "transaction_reference",
            unique: true);
    }
}
