import { createContext, useCallback, useContext, useEffect, useMemo, useState } from "react"
import { useQueryClient, type QueryClient } from "@tanstack/react-query"
import type { User } from "oidc-client-ts"

import { translate } from "@/shared/i18n"
import { logoutSession, redirectToSignIn, userManager } from "./session"
export interface AuthUser {
  id: string
  email: string
  name: string
  /** Keycloak proved the address (transfers and team invitations require it). */
  emailVerified: boolean
}

interface AuthContextValue {
  user: AuthUser | null
  isLoading: boolean
  isAuthenticated: boolean
  /** Starts the Authorization Code + PKCE redirect to Keycloak, returning to `from` afterwards. */
  login: (from?: string) => Promise<void>
  /** Opens Keycloak's registration page (prompt=create). */
  register: (from?: string) => Promise<void>
  /** RP-initiated logout (id_token_hint + post_logout_redirect_uri). */
  logout: () => Promise<void>
}

const AuthContext = createContext<AuthContextValue | null>(null)

/** Query keys that hold public data — they survive sign-in / sign-out. */
const PUBLIC_QUERY_ROOTS = new Set(["catalog", "event", "events-public", "categories", "ticket-type", "featured", "discover", "browse", "organizer", "availability"])

export function dropPrivateQueries(queryClient: QueryClient) {
  queryClient.removeQueries({
    predicate: (query) => !PUBLIC_QUERY_ROOTS.has(String(query.queryKey[0]))
  })
}

export function userFromOidc(user: User | null): AuthUser | null {
  if (!user || user.expired && !user.refresh_token) {
    return null
  }

  const sub = typeof user.profile.sub === "string" && user.profile.sub.length > 0 ? user.profile.sub : null

  if (!sub) {
    return null
  }

  const email = typeof user.profile.email === "string" ? user.profile.email : ""
  const name =
    (typeof user.profile.name === "string" && user.profile.name) ||
    (typeof user.profile.preferred_username === "string" && user.profile.preferred_username) ||
    email ||
    translate("common.you")

  return { id: sub, email, name, emailVerified: user.profile.email_verified === true }
}

function currentPath() {
  return window.location.pathname + window.location.search
}

/**
 * Keycloak owns authentication; the storefront only observes the oidc-client-ts
 * session (Authorization Code + PKCE). Credential entry never happens here.
 */
export function AuthProvider({ children }: { children: React.ReactNode }) {
  const queryClient = useQueryClient()
  const [authUser, setAuthUser] = useState<AuthUser | null>(null)
  const [isLoading, setIsLoading] = useState(true)

  useEffect(() => {
    let active = true

    void userManager
      .getUser()
      .catch(() => null)
      .then((user) => {
        if (!active) return
        setAuthUser(userFromOidc(user))
        setIsLoading(false)
      })

    const onLoaded = (user: User) => {
      if (!active) return
      setAuthUser((previous) => {
        const next = userFromOidc(user)
        // Same identity, renewed token: keep the object stable so nothing re-renders.
        return previous && next && previous.id === next.id ? previous : next
      })
      setIsLoading(false)
    }

    const onUnloaded = () => {
      if (!active) return
      setAuthUser(null)
      dropPrivateQueries(queryClient)
    }

    const onRenewError = () => {
      void userManager.removeUser()
    }

    userManager.events.addUserLoaded(onLoaded)
    userManager.events.addUserUnloaded(onUnloaded)
    userManager.events.addSilentRenewError(onRenewError)

    return () => {
      active = false
      userManager.events.removeUserLoaded(onLoaded)
      userManager.events.removeUserUnloaded(onUnloaded)
      userManager.events.removeSilentRenewError(onRenewError)
    }
  }, [queryClient])

  const login = useCallback((from?: string) => redirectToSignIn(from ?? currentPath()), [])
  const register = useCallback((from?: string) => redirectToSignIn(from ?? currentPath(), { register: true }), [])
  const logout = useCallback(() => logoutSession(), [])

  const value = useMemo<AuthContextValue>(
    () => ({
      user: authUser,
      isLoading,
      isAuthenticated: authUser !== null,
      login,
      register,
      logout
    }),
    [authUser, isLoading, login, register, logout]
  )

  return <AuthContext.Provider value={value}>{children}</AuthContext.Provider>
}

// eslint-disable-next-line react-refresh/only-export-components
export function useAuthContext(): AuthContextValue {
  const context = useContext(AuthContext)

  if (!context) {
    throw new Error("useAuthContext must be used inside <AuthProvider>")
  }

  return context
}
