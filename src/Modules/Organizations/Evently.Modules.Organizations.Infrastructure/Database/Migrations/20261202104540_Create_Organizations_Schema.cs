using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1861 // Prefer 'static readonly' fields over constant array arguments

namespace Evently.Modules.Organizations.Infrastructure.Database.Migrations;

    /// <inheritdoc />
    public partial class Create_Organizations_Schema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "organizations");

            migrationBuilder.CreateTable(
                name: "audit_log",
                schema: "organizations",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: true),
                    actor_id = table.Column<Guid>(type: "uuid", nullable: false),
                    action = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    target_id = table.Column<Guid>(type: "uuid", nullable: true),
                    outcome = table.Column<int>(type: "integer", nullable: false),
                    detail = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    occurred_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_audit_log", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "blocked_identities",
                schema: "organizations",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    kind = table.Column<int>(type: "integer", nullable: false),
                    value_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    masked_hint = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    source_organization_id = table.Column<Guid>(type: "uuid", nullable: true),
                    reason = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    blocked_by = table.Column<Guid>(type: "uuid", nullable: false),
                    blocked_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    is_active = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_blocked_identities", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "inbox_message_consumers",
                schema: "organizations",
                columns: table => new
                {
                    inbox_message_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_inbox_message_consumers", x => new { x.inbox_message_id, x.name });
                });

            migrationBuilder.CreateTable(
                name: "inbox_messages",
                schema: "organizations",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    type = table.Column<string>(type: "text", nullable: false),
                    content = table.Column<string>(type: "jsonb", maxLength: 2000, nullable: false),
                    occurred_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    processed_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    error = table.Column<string>(type: "text", nullable: true),
                    attempts = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    next_attempt_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_inbox_messages", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "organization_events",
                schema: "organizations",
                columns: table => new
                {
                    event_id = table.Column<Guid>(type: "uuid", nullable: false),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    status = table.Column<int>(type: "integer", nullable: false),
                    start_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    end_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    changed_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_organization_events", x => x.event_id);
                });

            migrationBuilder.CreateTable(
                name: "organizations",
                schema: "organizations",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: false),
                    slug = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    description = table.Column<string>(type: "character varying(1000)", maxLength: 1000, nullable: true),
                    layout = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    typeface = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    texture = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    surface_style = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    corner_style = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    ornament_style = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    headline_style = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    event_list_style = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    accent_color = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: true),
                    background_color = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: true),
                    foreground_color = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: true),
                    dark_accent_color = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: true),
                    dark_background_color = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: true),
                    dark_foreground_color = table.Column<string>(type: "character varying(7)", maxLength: 7, nullable: true),
                    tagline = table.Column<string>(type: "character varying(140)", maxLength: 140, nullable: true),
                    hero_banner_url = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    logo_url = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    website_url = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                    location = table.Column<string>(type: "character varying(120)", maxLength: 120, nullable: true),
                    status = table.Column<int>(type: "integer", nullable: false),
                    status_reason = table.Column<string>(type: "text", nullable: true),
                    status_changed_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    verification_requested_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    verification_request_note = table.Column<string>(type: "text", nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    seller_entity_type = table.Column<int>(type: "integer", nullable: true),
                    seller_legal_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                    seller_country_code = table.Column<string>(type: "character varying(2)", maxLength: 2, nullable: true),
                    seller_tax_id = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: true),
                    seller_address = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: true),
                    seller_billing_email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: true),
                    seller_vat_registered = table.Column<bool>(type: "boolean", nullable: true),
                    seller_time_zone = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    seller_updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    seller_agreement_version = table.Column<string>(type: "character varying(20)", maxLength: 20, nullable: true),
                    seller_agreement_accepted_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    seller_agreement_accepted_by = table.Column<Guid>(type: "uuid", nullable: true),
                    seller_agreement_accepted_from_ip = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_organizations", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "outbox_message_consumers",
                schema: "organizations",
                columns: table => new
                {
                    outbox_message_id = table.Column<Guid>(type: "uuid", nullable: false),
                    name = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_outbox_message_consumers", x => new { x.outbox_message_id, x.name });
                });

            migrationBuilder.CreateTable(
                name: "outbox_messages",
                schema: "organizations",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    type = table.Column<string>(type: "text", nullable: false),
                    content = table.Column<string>(type: "jsonb", maxLength: 2000, nullable: false),
                    occurred_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    processed_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    error = table.Column<string>(type: "text", nullable: true),
                    attempts = table.Column<int>(type: "integer", nullable: false, defaultValue: 0),
                    next_attempt_on_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_outbox_messages", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "organization_members",
                schema: "organizations",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    email = table.Column<string>(type: "character varying(320)", maxLength: 320, nullable: false),
                    role = table.Column<int>(type: "integer", nullable: false),
                    invited_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    joined_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_organization_members", x => x.id);
                    table.ForeignKey(
                        name: "fk_organization_members_organizations_organization_id",
                        column: x => x.organization_id,
                        principalSchema: "organizations",
                        principalTable: "organizations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "organization_seller_agreements",
                schema: "organizations",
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
                        principalSchema: "organizations",
                        principalTable: "organizations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_audit_log_organization_id_occurred_at_utc",
                schema: "organizations",
                table: "audit_log",
                columns: new[] { "organization_id", "occurred_at_utc" });

            migrationBuilder.CreateIndex(
                name: "ix_blocked_identities_kind_value_hash_is_active",
                schema: "organizations",
                table: "blocked_identities",
                columns: new[] { "kind", "value_hash", "is_active" });

            migrationBuilder.CreateIndex(
                name: "ix_inbox_messages_processed_on_utc_next_attempt_on_utc",
                schema: "organizations",
                table: "inbox_messages",
                columns: new[] { "processed_on_utc", "next_attempt_on_utc" });

            migrationBuilder.CreateIndex(
                name: "ix_organization_events_organization_id_status",
                schema: "organizations",
                table: "organization_events",
                columns: new[] { "organization_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ix_organization_members_email",
                schema: "organizations",
                table: "organization_members",
                column: "email");

            migrationBuilder.CreateIndex(
                name: "ix_organization_members_organization_id_email",
                schema: "organizations",
                table: "organization_members",
                columns: new[] { "organization_id", "email" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_organization_members_organization_id_user_id",
                schema: "organizations",
                table: "organization_members",
                columns: new[] { "organization_id", "user_id" },
                unique: true,
                filter: "user_id IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "ix_organization_members_user_id",
                schema: "organizations",
                table: "organization_members",
                column: "user_id");

            migrationBuilder.CreateIndex(
                name: "ix_organization_seller_agreements_organization_id_accepted_at_",
                schema: "organizations",
                table: "organization_seller_agreements",
                columns: new[] { "organization_id", "accepted_at_utc" });

            migrationBuilder.CreateIndex(
                name: "ix_organizations_slug",
                schema: "organizations",
                table: "organizations",
                column: "slug",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_outbox_messages_processed_on_utc_next_attempt_on_utc",
                schema: "organizations",
                table: "outbox_messages",
                columns: new[] { "processed_on_utc", "next_attempt_on_utc" });

            // Acceptances are evidence: once written they can never be changed or removed, not even by the application.
            migrationBuilder.Sql("""
                CREATE OR REPLACE FUNCTION organizations.reject_seller_agreement_change() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                    RAISE EXCEPTION 'organization_seller_agreements is append-only (% refused)', TG_OP;
                END;
                $$;

                CREATE TRIGGER organization_seller_agreements_append_only
                BEFORE UPDATE OR DELETE ON organizations.organization_seller_agreements
                FOR EACH ROW EXECUTE FUNCTION organizations.reject_seller_agreement_change();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS organization_seller_agreements_append_only ON organizations.organization_seller_agreements; DROP FUNCTION IF EXISTS organizations.reject_seller_agreement_change();");

            migrationBuilder.DropTable(
                name: "audit_log",
                schema: "organizations");

            migrationBuilder.DropTable(
                name: "blocked_identities",
                schema: "organizations");

            migrationBuilder.DropTable(
                name: "inbox_message_consumers",
                schema: "organizations");

            migrationBuilder.DropTable(
                name: "inbox_messages",
                schema: "organizations");

            migrationBuilder.DropTable(
                name: "organization_events",
                schema: "organizations");

            migrationBuilder.DropTable(
                name: "organization_members",
                schema: "organizations");

            migrationBuilder.DropTable(
                name: "organization_seller_agreements",
                schema: "organizations");

            migrationBuilder.DropTable(
                name: "outbox_message_consumers",
                schema: "organizations");

            migrationBuilder.DropTable(
                name: "outbox_messages",
                schema: "organizations");

            migrationBuilder.DropTable(
                name: "organizations",
                schema: "organizations");
        }
    }
