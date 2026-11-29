using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1861 // Prefer 'static readonly' fields over constant array arguments

namespace Evently.Modules.Events.Infrastructure.Database.Migrations;

/// <inheritdoc />
public partial class Seller_Profile_And_Agreement : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "seller_address",
            schema: "events",
            table: "organizations",
            type: "character varying(300)",
            maxLength: 300,
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "seller_agreement_accepted_at_utc",
            schema: "events",
            table: "organizations",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<Guid>(
            name: "seller_agreement_accepted_by",
            schema: "events",
            table: "organizations",
            type: "uuid",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "seller_agreement_accepted_from_ip",
            schema: "events",
            table: "organizations",
            type: "character varying(64)",
            maxLength: 64,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "seller_agreement_version",
            schema: "events",
            table: "organizations",
            type: "character varying(20)",
            maxLength: 20,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "seller_billing_email",
            schema: "events",
            table: "organizations",
            type: "character varying(254)",
            maxLength: 254,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "seller_country_code",
            schema: "events",
            table: "organizations",
            type: "character varying(2)",
            maxLength: 2,
            nullable: true);

        migrationBuilder.AddColumn<int>(
            name: "seller_entity_type",
            schema: "events",
            table: "organizations",
            type: "integer",
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "seller_legal_name",
            schema: "events",
            table: "organizations",
            type: "character varying(200)",
            maxLength: 200,
            nullable: true);

        migrationBuilder.AddColumn<string>(
            name: "seller_tax_id",
            schema: "events",
            table: "organizations",
            type: "character varying(40)",
            maxLength: 40,
            nullable: true);

        migrationBuilder.AddColumn<DateTime>(
            name: "seller_updated_at_utc",
            schema: "events",
            table: "organizations",
            type: "timestamp with time zone",
            nullable: true);

        migrationBuilder.AddColumn<bool>(
            name: "seller_vat_registered",
            schema: "events",
            table: "organizations",
            type: "boolean",
            nullable: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropColumn(
            name: "seller_address",
            schema: "events",
            table: "organizations");

        migrationBuilder.DropColumn(
            name: "seller_agreement_accepted_at_utc",
            schema: "events",
            table: "organizations");

        migrationBuilder.DropColumn(
            name: "seller_agreement_accepted_by",
            schema: "events",
            table: "organizations");

        migrationBuilder.DropColumn(
            name: "seller_agreement_accepted_from_ip",
            schema: "events",
            table: "organizations");

        migrationBuilder.DropColumn(
            name: "seller_agreement_version",
            schema: "events",
            table: "organizations");

        migrationBuilder.DropColumn(
            name: "seller_billing_email",
            schema: "events",
            table: "organizations");

        migrationBuilder.DropColumn(
            name: "seller_country_code",
            schema: "events",
            table: "organizations");

        migrationBuilder.DropColumn(
            name: "seller_entity_type",
            schema: "events",
            table: "organizations");

        migrationBuilder.DropColumn(
            name: "seller_legal_name",
            schema: "events",
            table: "organizations");

        migrationBuilder.DropColumn(
            name: "seller_tax_id",
            schema: "events",
            table: "organizations");

        migrationBuilder.DropColumn(
            name: "seller_updated_at_utc",
            schema: "events",
            table: "organizations");

        migrationBuilder.DropColumn(
            name: "seller_vat_registered",
            schema: "events",
            table: "organizations");
    }
}
