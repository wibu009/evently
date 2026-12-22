import { UserManager, WebStorageStateStore, type User } from "oidc-client-ts"

import { config } from "@/shared/lib/config"
import { getActiveLocale } from "@/shared/i18n"
/**
 * Authentication speaks the Authorization Code Flow with PKCE (S256) — the only
 * browser-appropriate flow under OAuth 2.1 (RFC 7636) and the browser-app BCP.
 * Keycloak owns all credential entry; this module never sees a password, and
 * tokens live in sessionStorage owned by oidc-client-ts.
 *
 * Invariants this module guarantees (and the tests in session.test.ts pin):
 *  - An anonymous visitor never triggers a renew, a removeUser or an
 *    "unauthorized" notification. Public pages must stay quiet.
 *  - Concurrent requests share one refresh; a burst of API calls with an
 *    expired token performs exactly one refresh-token grant.
 *  - The session is torn down at most once per failure, never per request.
 */

export const userManager = new UserManager({
  authority: config.oidc.authority,
  client_id: config.oidc.clientId,
  redirect_uri: `${window.location.origin}/auth/callback`,
  post_logout_redirect_uri: `${window.location.origin}/`,
  response_type: "code",
  scope: "openid profile email",
  // Studio and Console builds set VITE_OIDC_ACR_VALUES=2: every sign-in must include a second factor.
  ...(config.oidc.acrValues ? { acr_values: config.oidc.acrValues } : {}),
  userStore: new WebStorageStateStore({ store: window.sessionStorage }),
  // Renewal uses the refresh-token grant (Keycloak rotates refresh tokens,
  // max reuse 0) — no iframe and no third-party-cookie dependency.
  automaticSilentRenew: true,
  accessTokenExpiringNotificationTimeInSeconds: 60
})

let renewInFlight: Promise<User | null> | null = null
let teardownInFlight: Promise<void> | null = null

function renewOnce(): Promise<User | null> {
  renewInFlight ??= userManager
    .signinSilent()
    .catch(() => null)
    .finally(() => {
      renewInFlight = null
    })

  return renewInFlight
}

/** Drops the local session exactly once, even if many requests fail together. */
export function endLocalSession(): Promise<void> {
  teardownInFlight ??= userManager
    .getUser()
    .then((user) => (user ? userManager.removeUser() : undefined))
    .catch(() => undefined)
    .finally(() => {
      teardownInFlight = null
    })

  return teardownInFlight
}

/**
 * Leaves for the home page signed out. It drops the stored session without announcing it: the page that is still on
 * screen would answer the announcement by sending the visitor to the sign-in page.
 */
export async function leaveSignedOut(): Promise<void> {
  await userManager.storeUser(null).catch(() => undefined)
  window.location.assign("/")
}

/**
 * Returns a valid access token, renewing it when expired (refresh grant).
 * Returns null for anonymous visitors without side effects.
 */
export async function getValidAccessToken(): Promise<string | null> {
  const user = await userManager.getUser().catch(() => null)

  if (!user) {
    return null
  }

  if (!user.expired && user.access_token) {
    return user.access_token
  }

  if (!user.refresh_token) {
    await endLocalSession()
    return null
  }

  const renewed = await renewOnce()

  if (!renewed?.access_token) {
    await endLocalSession()
    return null
  }

  return renewed.access_token
}

/**
 * Starts the Authorization Code + PKCE flow against Keycloak.
 * `from` is carried through the flow's state and honored by the callback route.
 */
export async function redirectToSignIn(from?: string, options?: { register?: boolean }): Promise<void> {
  await userManager.signinRedirect({
    state: { from: sanitizeReturnPath(from) },
    extraQueryParams: { ui_locales: getActiveLocale() },
    // Keycloak 26 understands prompt=create and opens the registration page.
    ...(options?.register ? { prompt: "create" } : {})
  })
}

/** Only same-origin relative paths may be used as a post-login destination. */
export function sanitizeReturnPath(from: string | undefined | null): string {
  if (!from || !from.startsWith("/") || from.startsWith("//") || from.startsWith("/auth/callback")) {
    return "/"
  }

  return from
}

/** Callback route handler: exchanges the code (verifier vs Keycloak's challenge). */
export async function completeSignIn(): Promise<{ from: string }> {
  const user = await userManager.signinRedirectCallback()
  const state = user.state as { from?: string } | undefined

  // The step-up marker is deliberately kept: clearing it here let a challenge that a new sign-in
  // cannot satisfy send the app straight back to Keycloak, forever.

  return { from: sanitizeReturnPath(state?.from) }
}

/**
 * RP-initiated logout (OIDC): sends id_token_hint + post_logout_redirect_uri
 * so Keycloak ends the SSO session and returns the user to the storefront.
 */
export async function logoutSession(): Promise<void> {
  try {
    await userManager.signoutRedirect()
  } catch {
    // The SSO session may already be gone; drop the local state instead.
    await endLocalSession()
  }
}

/**
 * A request came back 401 although we sent a token: the session is no longer
 * accepted by the API, so drop it (once). Anonymous 401s are left alone.
 */
export function handleUnauthorizedResponse(hadToken: boolean): void {
  if (hadToken) {
    void endLocalSession()
  }
}

/**
 * RFC 10005 step-up: sensitive endpoints answer insufficient LoA with
 * 401 + `WWW-Authenticate: Bearer error="insufficient_user_authentication"`.
 */
const STEP_UP_CHALLENGE = /error="?insufficient_user_authentication"?/i
const STEP_UP_ATTEMPTED_AT = "evently:step-up-attempted-at"
const STEP_UP_ACR_VALUES = "2"
const STEP_UP_ATTEMPT_WINDOW_MS = 60_000

/** The claims of an access token (read only to decide what to ask the IdP for; the API validates the token itself). */
function tokenClaims(accessToken: string | undefined): { acr?: unknown; auth_time?: unknown } {
  try {
    const payload = accessToken?.split(".")[1]
    if (!payload) {
      return {}
    }

    const json = atob(payload.replace(/-/g, "+").replace(/_/g, "/").padEnd(Math.ceil(payload.length / 4) * 4, "="))

    return JSON.parse(json) as { acr?: unknown; auth_time?: unknown }
  } catch {
    return {}
  }
}

/** The `acr` (Level of Assurance) in an access token; 0 when absent or unreadable. */
export function tokenLevel(accessToken: string | undefined): number {
  const level = Number(tokenClaims(accessToken).acr)

  return Number.isFinite(level) ? level : 0
}

/** Seconds since the person last signed in (`auth_time`); null when the token does not say. */
export function tokenAgeSeconds(accessToken: string | undefined, nowMs: number = Date.now()): number | null {
  const authTime = Number(tokenClaims(accessToken).auth_time)

  return Number.isFinite(authTime) && authTime > 0 ? Math.max(0, Math.floor(nowMs / 1000 - authTime)) : null
}

/** The `max_age` (seconds) a step-up challenge asks for, when the API wants a recent sign-in. */
export function stepUpMaxAge(response: Response): number | null {
  const match = /max_age="?(\d{1,9})"?/i.exec(response.headers.get("www-authenticate") ?? "")

  return match ? Number(match[1]) : null
}

/** True when the response is a step-up challenge rather than a plain 401. */
export function isStepUpChallenge(response: Response): boolean {
  return STEP_UP_CHALLENGE.test(response.headers.get("www-authenticate") ?? "")
}

/**
 * Re-runs the authorization request with `acr_values=2` so Keycloak forces a
 * second-factor step (TOTP / passkey) before the operation, and with `max_age`
 * when the API wants a recent sign-in (money and access changes), which makes
 * Keycloak ask for the credentials again. Only attempts once per window to avoid
 * challenge loops when the IdP cannot satisfy the request. Returns false when no
 * redirect happened.
 */
export async function requestStepUpAuthentication(maxAgeSeconds: number | null = null): Promise<boolean> {
  // A token that already carries LoA 2 (and, when asked, a recent sign-in) cannot be improved by signing in again.
  const current = await userManager.getUser()
  if (current && tokenLevel(current.access_token) >= Number(STEP_UP_ACR_VALUES)) {
    const age = tokenAgeSeconds(current.access_token)
    if (maxAgeSeconds === null || (age !== null && age <= maxAgeSeconds)) {
      return false
    }
  }

  const attemptedAt = sessionStorage.getItem(STEP_UP_ATTEMPTED_AT)
  if (attemptedAt && Date.now() - Number(attemptedAt) < STEP_UP_ATTEMPT_WINDOW_MS) {
    return false
  }

  sessionStorage.setItem(STEP_UP_ATTEMPTED_AT, String(Date.now()))

  await userManager.signinRedirect({
    state: { from: sanitizeReturnPath(window.location.pathname + window.location.search) },
    ...(maxAgeSeconds === null ? {} : { max_age: maxAgeSeconds }),
    extraQueryParams: { acr_values: STEP_UP_ACR_VALUES, ui_locales: getActiveLocale() }
  })

  return true
}
