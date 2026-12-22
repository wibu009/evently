---
name: threat-model
description: >
  Lightweight threat modeling for Evently changes, assuming the attacker has the full public source code and can run their
  own copy. Use before building or changing an endpoint, webhook, integration event, money flow, identity flow, file/URL
  handling, or anything that stores or exposes personal data. Produces a threat table with mitigations and the tests that
  prove them.
---

# Threat model (public-source assumption)

Goal: show that even an attacker who knows exactly how the code works cannot abuse the feature, or can only do so at a cost
that the controls make impractical. If a mitigation is "they won't know the URL/id/format", it is not a mitigation.

## 1. Describe the change (5 lines)

What does it do, who calls it, which data and money does it touch, which modules/services/hosts, what is new on the
network surface (route, queue, webhook, internal call).

## 2. Assets and actors

Assets in Evently: customer accounts and personal data, tickets and QR codes, orders and payments, seller credentials and
payouts, organizer accounts and audit logs, event content (takedown/legal), platform fees, the identity provider, signing
and encryption keys. Actors: anonymous visitor, customer, organizer member by role, other organization's member, Evently
staff, a compromised service, a gateway/webhook sender, an attacker with the source running a modified client.

## 3. Trust boundaries to cross-check

Browser → Gateway → API (tokens, policies) · API → database (parameters) · Ticketing ↔ Payments (internal key, events) ·
Payments → provider (credentials, webhooks back) · Keycloak ↔ apps (flows, step-up) · outbound fetches (URLs) · email.

## 4. Walk the abuse cases (pick every one that applies)

| Class | Questions |
|---|---|
| Spoofing | Can a caller act as someone else by changing an id, header, claim, webhook body or return URL? |
| Tampering | Can client-supplied amounts, prices, quantities, roles or statuses change server decisions? Mass assignment? |
| Repudiation | Is every privileged or money action audited with actor and outcome, denied attempts included? |
| Information disclosure | Does a foreign id leak existence (`403` vs `404`)? Do errors, logs, emails or exports leak data/secrets? Enumeration of tickets, promo codes, users, orders? |
| Denial of service | Unbounded lists, expensive queries, large uploads/bodies, anonymous costly endpoints, queue floods, lock contention? |
| Elevation of privilege | Role change paths, missing capability checks, step-up bypass, staff-only actions reachable by organizers, client-app confusion (`azp`)? |
| Tenant isolation | Can organization A read or change B's events, orders, payouts, members, files? Cache keys scoped? |
| Money | Double charge/refund, race on stock or promo use, partial refund math, fee bypass, webhook forgery or replay, wrong-connection reconcile, currency mismatch? |
| Tickets | QR forgery/replay, transfer hijack, duplicate check-in, resale abuse, enumeration of ticket ids? |
| Injection | SQL, header, email, log, CSV/formula, markdown/HTML, URL (SSRF/open redirect), path, template? |
| Supply chain / config | New package or image risk; defaults that work in production; dev-only code reachable in prod? |
| Automation | Scripts, scrapers, credential stuffing, card testing, sign-up spam: where is the limit? |

## 5. Output (keep in the PR description or `docs/`)

| # | Threat | Impact | Mitigation (control, not secrecy) | Test that fails without it |
|---|---|---|---|---|

Also record: new anonymous surface (and its abuse limit), new secrets/config (and their fail-closed validator), data
retention and logging decisions, residual risk and who accepted it.

## 6. Rules of thumb

- Authorization by server policy + membership, never by hidden ids or client state.
- Idempotency keys and unique constraints for anything repeatable; tests under concurrency.
- Prefer removing a feature or narrowing its scope to adding a control you cannot test.
- If you find an existing weakness while modeling, tell the user privately in chat and fix it in its own change; do not
  describe unfixed vulnerabilities in public docs, commits or PR text.
