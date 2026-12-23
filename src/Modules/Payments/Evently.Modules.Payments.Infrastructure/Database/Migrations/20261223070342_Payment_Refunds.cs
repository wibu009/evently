using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1861 // Constant arrays as arguments: generated migration code, runs once.

namespace Evently.Modules.Payments.Infrastructure.Database.Migrations;

/// <inheritdoc />
public partial class Payment_Refunds : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<int>(
            name: "dispute",
            schema: "payments",
            table: "payments",
            type: "integer",
            nullable: false,
            defaultValue: 0);

        migrationBuilder.CreateTable(
            name: "payment_refunds",
            schema: "payments",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                payment_id = table.Column<Guid>(type: "uuid", nullable: false),
                amount = table.Column<decimal>(type: "numeric", nullable: false),
                currency = table.Column<string>(type: "character varying(3)", maxLength: 3, nullable: false),
                source = table.Column<int>(type: "integer", nullable: false),
                status = table.Column<int>(type: "integer", nullable: false),
                provider_reference = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                failure_reason = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                attempts = table.Column<int>(type: "integer", nullable: false),
                next_action_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                completed_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_payment_refunds", x => x.id);
                table.CheckConstraint("ck_payment_refunds_amount", "amount > 0");
                table.ForeignKey(
                    name: "fk_payment_refunds_payments_payment_id",
                    column: x => x.payment_id,
                    principalSchema: "payments",
                    principalTable: "payments",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "ix_payment_refunds_next_action_at_utc",
            schema: "payments",
            table: "payment_refunds",
            column: "next_action_at_utc",
            filter: "next_action_at_utc IS NOT NULL");

        migrationBuilder.CreateIndex(
            name: "ix_payment_refunds_payment_id_provider_reference",
            schema: "payments",
            table: "payment_refunds",
            columns: new[] { "payment_id", "provider_reference" },
            unique: true,
            filter: "provider_reference IS NOT NULL");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "payment_refunds",
            schema: "payments");

        migrationBuilder.DropColumn(
            name: "dispute",
            schema: "payments",
            table: "payments");
    }
}
