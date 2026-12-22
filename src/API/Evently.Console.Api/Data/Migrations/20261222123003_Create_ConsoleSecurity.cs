using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable
#pragma warning disable CA1861 // Constant arrays as arguments: generated migration code, runs once.

namespace Evently.Console.Api.Data.Migrations;

/// <inheritdoc />
internal partial class Create_ConsoleSecurity : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "console");

        migrationBuilder.CreateTable(
            name: "export_approvals",
            schema: "console",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                requester_id = table.Column<Guid>(type: "uuid", nullable: false),
                scope = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                resource = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                status = table.Column<int>(type: "integer", nullable: false),
                requested_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                expires_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                decided_by = table.Column<Guid>(type: "uuid", nullable: true),
                decided_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                used_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_export_approvals", x => x.id);
                table.CheckConstraint("ck_export_approvals_second_person", "decided_by IS NULL OR decided_by <> requester_id");
            });

        migrationBuilder.CreateTable(
            name: "security_log",
            schema: "console",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                staff_id = table.Column<Guid>(type: "uuid", nullable: false),
                action = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: false),
                outcome = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: false),
                scope = table.Column<string>(type: "character varying(60)", maxLength: 60, nullable: true),
                resource = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true),
                reference_id = table.Column<Guid>(type: "uuid", nullable: true),
                client_address = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                occurred_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_security_log", x => x.id);
            });

        migrationBuilder.CreateTable(
            name: "staff_accounts",
            schema: "console",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                email = table.Column<string>(type: "character varying(320)", maxLength: 320, nullable: true),
                display_name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                first_seen_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                last_seen_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                locked_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                locked_by = table.Column<Guid>(type: "uuid", nullable: true),
                lock_reason = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_staff_accounts", x => x.id);
            });

        migrationBuilder.CreateIndex(
            name: "ix_export_approvals_requester_id_scope_resource",
            schema: "console",
            table: "export_approvals",
            columns: new[] { "requester_id", "scope", "resource" });

        migrationBuilder.CreateIndex(
            name: "ix_export_approvals_status_expires_at_utc",
            schema: "console",
            table: "export_approvals",
            columns: new[] { "status", "expires_at_utc" });

        migrationBuilder.CreateIndex(
            name: "ix_security_log_occurred_at_utc",
            schema: "console",
            table: "security_log",
            column: "occurred_at_utc");

        migrationBuilder.CreateIndex(
            name: "ix_security_log_staff_id_occurred_at_utc",
            schema: "console",
            table: "security_log",
            columns: new[] { "staff_id", "occurred_at_utc" });

        // The log is evidence against an insider or a stolen account, so the application itself cannot rewrite it.
        migrationBuilder.Sql(
            """
            CREATE FUNCTION console.refuse_security_log_change() RETURNS trigger LANGUAGE plpgsql AS $$
            BEGIN
                RAISE EXCEPTION 'console.security_log is append-only';
            END;
            $$;

            CREATE TRIGGER security_log_append_only
            BEFORE UPDATE OR DELETE OR TRUNCATE ON console.security_log
            FOR EACH STATEMENT EXECUTE FUNCTION console.refuse_security_log_change();
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "export_approvals",
            schema: "console");

        migrationBuilder.DropTable(
            name: "security_log",
            schema: "console");

        migrationBuilder.DropTable(
            name: "staff_accounts",
            schema: "console");

        migrationBuilder.Sql("DROP FUNCTION console.refuse_security_log_change();");
    }
}
