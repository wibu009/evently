# Console isolation and staff-account takeover

How the platform side (Console, Evently staff) is separated from the organization side (Studio) and from fans
(Storefront), and what still holds when a staff account is in the wrong hands.

## Two surfaces

| | Marketplace | Console |
|---|---|---|
| People | fans, organizers | Evently staff |
| Web apps | Storefront, Studio | Console |
| Keycloak realm | `evently` | `evently-staff` (no self-registration) |
| API host | `Evently.Api`, `Evently.Ticketing.Api`, `Evently.Payments.Api` behind `Evently.Gateway` | `Evently.Console.Api`, never behind the gateway |
| Token audience | the marketplace APIs | `evently-console-api` |
| Endpoints | everything implementing `IEndpoint` | everything implementing `IConsoleEndpoint` (`console/*`) |

- An account exists in one realm only. Being an administrator in one realm means nothing in the other: a host accepts the
  issuer and audience of its own realm and answers `401` to every other token.
- Every host states its `HostSurface` when it registers modules. A marketplace host does not map a single `console/*` route,
  so there is no route to forget a policy on. Tests in `ConsoleIsolationTests` check both directions.
- The database is shared. The Console host has its own schema (`console`) and uses the modules' own handlers for the rest.

## Threat model: the staff account is already stolen

Password, second factor and session of one staff member are assumed to be in an attacker's hands. The goal is that they
cannot take the users' data with them, cannot hide, and can be stopped at once.

| Attack | Answer |
|---|---|
| Use the account from anywhere | `Console:AllowedNetworks` (CIDR). Empty or too broad refuses to start; other addresses are refused before authentication |
| Read users' personal data on normal pages | Names, emails and similar fields are masked by the server (`PersonalDataMask`); the full value is not in the response |
| Reveal records one by one | Needs a sign-in within 15 minutes, a written reason and quota (`DailyReveals`); every reveal is logged before the data leaves |
| Export a whole list | The same, plus the approval of a **second** member of staff for exactly that file, usable once and for a limited time |
| Approve one's own export | Refused in the code and by a database constraint |
| Keep trying over the limit | The account locks itself after `DeniedAttemptsBeforeLock` attempts |
| Keep using a token after being locked | The lock is read from the database on every request, not from the token |
| Erase the traces | `console.security_log` is append-only (database trigger); alerts go to a mailbox outside the Console |
| Move from Studio or the Storefront into the Console | Different realm, issuer, audience, host and network |

Limits of this design, to plan for in operations:

- Two staff accounts taken over together can approve each other's exports. Alerts and quotas are what is left then.
- Somebody with direct access to the database or to Keycloak's own administration is outside this model. Keep both off the
  public network, with their own credentials and second factor.
- Locking needs no fresh second factor, so that it is never delayed; unlocking does, and nobody can unlock themselves. A
  thief can therefore lock colleagues out, but gains no data by it. Recovery: disable the stolen account in the
  `evently-staff` realm, create a fresh staff account there, and unlock the others with it.

## Operating it

- Configuration: `Console:*` in `src/API/Evently.Console.Api/appsettings.json`. Outside Development the host refuses to start
  without an allowlist, https origins and issuers, its own audience, an alert mailbox and SMTP.
- A team of one can set `Console:DataProtection:ExportApprovalRequired=false`. That removes the second person, so the
  recommended setup is two staff accounts with separate devices.
- Suspicious activity: Console → Security → lock the account, end its sessions and reset its credentials in the
  `evently-staff` realm, then read the security log for what was opened.
- Staff accounts are created in the `evently-staff` realm. An administrator of the marketplace realm has no access until then.

## Adding a staff feature

1. Implement `IConsoleEndpoint` (never `IEndpoint`) with `AppPolicies.PlatformAdmin`, and
   `StepUpPolicies.RecentSensitiveAction` for anything that changes money, access or visibility.
2. Mask personal data in the default response. Full values go through an endpoint with
   `.RequirePersonalDataAccess(...)` (`Reveal` or `Export`), naming the parameters that identify the record.
3. Add the negative tests: a marketplace token, a missing reason, a used-up quota, a missing approval.
