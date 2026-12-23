using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Evently.Modules.Events.Infrastructure.Database.Migrations;

/// <inheritdoc />
public partial class Event_Currency : Migration
{
    private static readonly string[] OrganizationAndStatus = ["organization_id", "status"];

    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.AddColumn<string>(
            name: "currency",
            schema: "events",
            table: "events",
            type: "character varying(3)",
            maxLength: 3,
            nullable: true);

        // Tiers used to carry a currency each. The event takes the one its dearest paid tier sells in, then any tier's,
        // then the usual one of the seller's country (the same table as Currencies.ForCountry when this was written).
        migrationBuilder.Sql(
            """
            UPDATE events.ticket_types SET currency = upper(trim(currency)) WHERE currency <> upper(trim(currency));

            UPDATE events.events e
            SET currency = COALESCE(
                (SELECT tt.currency
                 FROM events.ticket_types tt
                 WHERE tt.event_id = e.id AND char_length(tt.currency) = 3
                 ORDER BY (tt.price > 0) DESC, tt.price DESC, tt.id
                 LIMIT 1),
                (SELECT CASE
                    WHEN o.seller_country_code IN ('AT','BE','BG','CY','DE','EE','ES','FI','FR','GR','HR','IE','IT','LT','LU','LV','MT','NL','PT','SI','SK') THEN 'EUR'
                    WHEN o.seller_country_code = 'GB' THEN 'GBP'
                    WHEN o.seller_country_code IN ('CH','LI') THEN 'CHF'
                    WHEN o.seller_country_code = 'SE' THEN 'SEK'
                    WHEN o.seller_country_code = 'NO' THEN 'NOK'
                    WHEN o.seller_country_code = 'DK' THEN 'DKK'
                    WHEN o.seller_country_code = 'CA' THEN 'CAD'
                    WHEN o.seller_country_code = 'AU' THEN 'AUD'
                    WHEN o.seller_country_code = 'NZ' THEN 'NZD'
                    WHEN o.seller_country_code = 'SG' THEN 'SGD'
                    WHEN o.seller_country_code = 'HK' THEN 'HKD'
                    WHEN o.seller_country_code = 'JP' THEN 'JPY'
                    WHEN o.seller_country_code = 'KR' THEN 'KRW'
                    WHEN o.seller_country_code = 'VN' THEN 'VND'
                    WHEN o.seller_country_code = 'TH' THEN 'THB'
                    WHEN o.seller_country_code = 'MY' THEN 'MYR'
                    WHEN o.seller_country_code = 'PH' THEN 'PHP'
                    WHEN o.seller_country_code = 'ID' THEN 'IDR'
                    WHEN o.seller_country_code = 'IN' THEN 'INR'
                 END
                 FROM events.organizations o
                 WHERE o.id = e.organization_id),
                'USD');
            """);

        migrationBuilder.AlterColumn<string>(
            name: "currency",
            schema: "events",
            table: "events",
            type: "character varying(3)",
            maxLength: 3,
            nullable: false,
            oldClrType: typeof(string),
            oldType: "character varying(3)",
            oldMaxLength: 3,
            oldNullable: true);

        // From here on the database refuses a tier in another currency than its event, and moves the tiers along when a
        // draft changes currency. Drafts that mixed currencies are aligned (publishing checks every price again); events
        // already on sale keep what buyers saw, and then the constraint only covers rows written from now on.
        migrationBuilder.Sql(
            """
            UPDATE events.ticket_types tt
            SET currency = e.currency
            FROM events.events e
            WHERE e.id = tt.event_id AND e.status = 0 AND tt.currency <> e.currency;

            ALTER TABLE events.events ADD CONSTRAINT ak_events_id_currency UNIQUE (id, currency);

            ALTER TABLE events.ticket_types
                ADD CONSTRAINT fk_ticket_types_events_event_id_currency
                FOREIGN KEY (event_id, currency) REFERENCES events.events (id, currency)
                ON UPDATE CASCADE
                NOT VALID;

            DO $$
            BEGIN
                IF NOT EXISTS (
                    SELECT 1
                    FROM events.ticket_types tt
                    JOIN events.events e ON e.id = tt.event_id
                    WHERE tt.currency <> e.currency)
                THEN
                    ALTER TABLE events.ticket_types VALIDATE CONSTRAINT fk_ticket_types_events_event_id_currency;
                END IF;
            END $$;
            """);

        migrationBuilder.CreateTable(
            name: "payment_connections",
            schema: "events",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                organization_id = table.Column<Guid>(type: "uuid", nullable: false),
                status = table.Column<int>(type: "integer", nullable: false),
                supported_currencies = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                changed_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_payment_connections", x => x.id);
            });

        migrationBuilder.CreateIndex(
            name: "ix_payment_connections_organization_id_status",
            schema: "events",
            table: "payment_connections",
            columns: OrganizationAndStatus);

        // One-time fill of the replica. The Payments module owns the connections and its events keep the copy current;
        // on a new database its table may not exist yet and there is nothing to copy.
        migrationBuilder.Sql(
            """
            DO $$
            BEGIN
                IF to_regclass('payments.payment_connections') IS NOT NULL THEN
                    INSERT INTO events.payment_connections (id, organization_id, status, supported_currencies, changed_at_utc)
                    SELECT id, organization_id, status, supported_currencies, created_at_utc
                    FROM payments.payment_connections
                    ON CONFLICT (id) DO NOTHING;
                END IF;
            END $$;
            """);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "payment_connections",
            schema: "events");

        migrationBuilder.Sql(
            """
            ALTER TABLE events.ticket_types DROP CONSTRAINT IF EXISTS fk_ticket_types_events_event_id_currency;
            ALTER TABLE events.events DROP CONSTRAINT IF EXISTS ak_events_id_currency;
            """);

        migrationBuilder.DropColumn(
            name: "currency",
            schema: "events",
            table: "events");
    }
}
