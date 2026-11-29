using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1861 // Prefer 'static readonly' fields over constant array arguments

namespace Evently.Modules.Events.Infrastructure.Database.Migrations;

/// <inheritdoc />
public partial class Seller_Agreement_History_And_Time_Zone : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "seller_time_zone",
            schema: "events",
            table: "organizations",
            type: "character varying(64)",
            maxLength: 64,
            nullable: true);

        migrationBuilder.CreateTable(
            name: "organization_seller_agreements",
            schema: "events",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                version = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: false),
                agreement_text_sha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                accepted_by = table.Column<Guid>(type: "uuid", nullable: false),
                accepted_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                client_ip = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                user_agent = table.Column<string>(type: "character varying(400)", maxLength: 400, nullable: true),
                seller_snapshot = table.Column<string>(type: "jsonb", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_organization_seller_agreements", x => x.id);
                table.ForeignKey(
                    name: "fk_organization_seller_agreements_organizations_organization_id",
                    column: x => x.organization_id,
                    principalSchema: "events",
                    principalTable: "organizations",
                    principalColumn: "id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateIndex(
            name: "ix_organization_seller_agreements_organization_id_accepted_at_",
            schema: "events",
            table: "organization_seller_agreements",
            columns: new[] { "organization_id", "accepted_at_utc" });
    
        // Sellers recorded before time zones existed: their country's zone (UTC where a country has several).
        migrationBuilder.Sql("""
            UPDATE events.organizations
            SET seller_time_zone = CASE seller_country_code
                WHEN 'VN' THEN 'Asia/Ho_Chi_Minh' WHEN 'TH' THEN 'Asia/Bangkok' WHEN 'SG' THEN 'Asia/Singapore'
                WHEN 'JP' THEN 'Asia/Tokyo' WHEN 'KR' THEN 'Asia/Seoul' WHEN 'PH' THEN 'Asia/Manila'
                WHEN 'DE' THEN 'Europe/Berlin' WHEN 'FR' THEN 'Europe/Paris' WHEN 'NL' THEN 'Europe/Amsterdam'
                WHEN 'IT' THEN 'Europe/Rome' WHEN 'ES' THEN 'Europe/Madrid' WHEN 'GB' THEN 'Europe/London'
                ELSE 'UTC' END
            WHERE seller_legal_name IS NOT NULL AND seller_time_zone IS NULL;
            """);

        // Acceptances are evidence: once written they can never be changed or removed, not even by the application.
        migrationBuilder.Sql("""
            CREATE OR REPLACE FUNCTION events.reject_seller_agreement_change() RETURNS trigger LANGUAGE plpgsql AS $$
            BEGIN
                RAISE EXCEPTION 'organization_seller_agreements is append-only (% refused)', TG_OP;
            END;
            $$;

            CREATE TRIGGER organization_seller_agreements_append_only
            BEFORE UPDATE OR DELETE ON events.organization_seller_agreements
            FOR EACH ROW EXECUTE FUNCTION events.reject_seller_agreement_change();
            """);
}

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("DROP TRIGGER IF EXISTS organization_seller_agreements_append_only ON events.organization_seller_agreements; DROP FUNCTION IF EXISTS events.reject_seller_agreement_change();");

        migrationBuilder.DropTable(
            name: "organization_seller_agreements",
            schema: "events");

        migrationBuilder.DropColumn(
            name: "seller_time_zone",
            schema: "events",
            table: "organizations");
    }
}
