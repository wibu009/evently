# AI agent accounts (always on)

The development seeder creates two accounts that are **dedicated to AI agents doing local development**. This applies to
every AI agent used on this repository (Claude, Antigravity, Copilot, Codex, Cursor, any other), not to one tool.

| Account | Use |
|---|---|
| `ai.organizer@evently.local` | Studio and Storefront. Owns the empty **AI Sandbox** organization (`ai-sandbox`). |
| `ai.admin@evently.local` | Console. It lives in the separate staff realm `evently-staff`; the marketplace realm does not know it. |

Password: `DemoPassword` in `src/API/Evently.Api/Seeding/DemoCredentials.cs`. Second factor: a standard TOTP (SHA-1,
6 digits, 30 s) whose secret is the `AiOtpSecret` constant in the same file; Keycloak takes the HMAC key from the UTF-8
bytes of that text. See `local-dev-env` for the sign-in procedure.

## Rules

1. **AI agents use these accounts, and only these, for anything that needs a sign-in** (browser checks, end-to-end runs,
   manual API calls, screenshots). Never use the human developer's accounts (`organizer@`, `admin@`, `member@`,
   `promoter@` and any account the user created) and never their authenticator device.
2. **Never touch the human accounts' credentials**: do not reset their passwords, enroll, replace or delete their OTP
   devices, change their roles, or end their sessions.
3. **Local only.** These credentials are public (they are in the repository). Use them only against `localhost`
   services. Never type them into another host, never add them to a deployed environment, a demo, staging or production
   configuration, and never reuse the same values for anything real.
4. **Opt-in seeding.** The accounts exist only when `SampleData:AiAgentAccounts=true`, which only the local run profiles
   set (docker-compose, Aspire, `Evently.Api` launch settings). A shared or internet-reachable environment must leave it
   unset (the default is off) and must not run in Development mode.
5. **Work in the AI Sandbox organization**, not in the sample catalog organizations, so agent experiments (events, orders,
   promo codes, tickets) do not pollute the data the developer is looking at. Clean up what you create when you finish.
6. **Do not grant these accounts more than they have.** No extra roles, no membership in other organizations, no
   verification of the sandbox organization unless the user asks (it is unverified on purpose: the starter-plan limits apply).
7. **No secrets in output.** Do not print the password, the OTP secret or a one-time code into commit messages, PR text,
   docs you add, screenshots, logs or chat; point to the constant instead. Compute codes in a throwaway script outside the
   repository; do not commit tooling that computes them.
8. If the accounts are missing, the stack was reset or the flag is off: say so and ask the user; do not create ad-hoc
   accounts with weaker rules and do not borrow the developer's.
