# Evently — marketplace plan

Evently is a **platform**, not a ticket seller: each organization runs its own events, ticket tiers, door
check-in and revenue; Evently earns a percentage **platform fee**.

---

## 1. Three apps, three jobs, no overlap

| App | Users | OIDC client | Dev / Docker port | Scope |
|---|---|---|---|---|
| **Storefront** | Fans | `evently-public-client` | 5173 / 3000 | Discover, buy, ticket wallet, transfers |
| **Studio** (replaces Backstage) | Organizers and their staff | `evently-studio` | 5174 / 3001 | Orgs, events, tiers, event pages, discounts, **door check-in**, revenue |
| **Console** | Evently staff | `evently-console` | 5175 / 3002 | Verify/suspend orgs, fee plans, reconciliation, disputes |

Separation rules (enforced on the **server**; the UI only reflects them):

- Each app has its own OIDC client; APIs check `azp`. A Storefront token **cannot** manage events or scan
  tickets; a Studio token **cannot** buy tickets; a Console token works only in the Console.
- **Evently staff** accounts (`platform-admin`) are refused by Keycloak in Storefront and Studio and can only
  sign in to the Console (MFA required).
- An organizer **can** still buy tickets with the same identity, but buying happens only in the Storefront and
  organizing only in Studio: two sessions, two permission sets.
- Door check-in lives **in Studio** (*Door staff* role), for the org's own events only.

## 2. Multi-tenancy

- `Organization` (name, slug, logo, verification status) + `Membership` (user, role).
- Roles and permissions:

| Role | Events & tiers | Event page | Discounts | Check-in | Revenue | Members |
|---|---|---|---|---|---|---|
| Owner | ✔ | ✔ | ✔ | ✔ | ✔ | ✔ |
| Manager | ✔ | ✔ | ✔ | ✔ | view | — |
| Finance | — | — | — | — | ✔ (refunds) | — |
| Door staff | — | — | — | ✔ | — | — |

- Every management command carries `ActorId`; one pipeline behavior checks the actor's role in the **org that
  owns the resource**, so guessing another org's IDs gets nothing.
- Self-service: anyone signed in to Studio can create an org (*unverified* by default, with a ticket cap until
  the Console verifies it — anti-fraud).

### Multi-tenant architecture (decided)

**Logical multi-tenancy**: shared database and schema, seller data carries `organization_id`; each module has
**one** enforcement point (pipeline behavior) for org roles; Ticketing/Attendance keep member and event→org
replicas via integration events; isolation tests per resource type; Postgres **Row-Level Security** later as
the last line of defense. No database/schema/deployment per org (only for special enterprise customers).

## 3. Platform fee

Defaults (configurable in the Console, applied per org per calendar year):

- **Free** until the org's ticket revenue reaches a **threshold** (default USD 10,000/year).
  Each currency has its own allowance and its own count; nothing is converted.
- Above it: **2% + USD 0.25 per paid ticket** (a round local amount in other currencies), capped at **5% of the ticket price**; free tickets pay nothing.
- The **organizer pays** the fee (deducted from proceeds); fans see the org's price. ("Pass fee to buyer" is
  a later option.)
- Every paid order writes a **revenue ledger** entry (gross, fee, net); refunds write matching negative entries
  (fee refunded pro rata). Studio breaks revenue down by event, tier and day.

## 4. Fan experience and organizer customization

- **Rich tiers**: description, area (standing/seated), perks and gifts with images, strike-through compare-at
  price, max tickets per order.
- **Venue**: name, address, coordinates; OpenStreetMap on the event page with directions to Google Maps /
  Apple Maps / Waze; organizer's **venue map** image next to the tiers.
- **Event page**: ready-made templates (Poster, Cinematic, Editorial, Split + suggested palettes) plus full
  customization (fonts, contrast-checked colors, texture, tagline, hero image/video, gallery with
  YouTube/Vimeo/mp4).
- **Discovery** like an app, not an admin table: *Trending*, *New*, *This weekend*, *On sale*, *By category*
  rails; infinite-scroll search with **cursor pagination** (no offsets).

## 5. Secure ticket transfer

1. The holder sends a transfer to the recipient's **email** → **step-up auth** (OTP/passkey) required, so a
   stolen password alone can't move tickets.
2. The ticket becomes *transferring*; the **holder gets an email** with a cancel button.
3. The recipient must **sign in with that email** and accept within 48 hours, or it expires.
4. On acceptance the QR code is **reissued** and the old one revoked; both sides get a confirmation email.
5. Limits: one pending transfer per ticket; transfers lock before the event starts (per-event setting).

## 6. High load and large-scale check-in — phase 2 (to discuss)

- **Virtual waiting room** at on-sale: Redis queue, admit at the rate the system can take, show real position.
- **Real-time availability** (SSE) from a Redis counter kept in sync with Postgres.
- Horizontal scale: stateless APIs, autoscale on CPU + RabbitMQ queue length (Kubernetes HPA/KEDA), catalog on
  a CDN, per-user rate limits.
- **Offline-first check-in**: QR codes carry **signed** tickets (Ed25519) verified on the scanner without a
  network round trip; preload the event's tickets, record scans locally, sync in batches; detect duplicates
  across gates. Target < 200 ms per scan on poor networks.
- **Seat maps** (seat holds, no double booking) and standing areas drawn on the map.
- Automatic payouts via **Stripe Connect** (organizer KYC, platform fee split at payment).

## 7. Open questions

- **"AI stamp"** — what is meant? Options:
  - *AI keepsake stamp*: after check-in the ticket gets an AI sticker in the event's style → a collectible to
    share.
  - *AI poster/hero*: generate the hero image and palette from the event description.
  - *AI ticket design*: the organizer describes it, AI generates each tier's ticket background.
- Final free threshold and fee percentage.
- Whether unverified orgs may sell paid tickets (or free tickets only).

## 8. Delivery order

**Phase 1 (now)**: multi-tenancy + org roles → three apps → tiers, venues and templated event pages → secure
transfers → platform fee and revenue ledger → new discovery.

**Phase 2**: signed offline-first check-in, waiting room and real-time stock, seat maps, Stripe Connect.

**Phase 3**: AI features (once agreed).
