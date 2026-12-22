import { createContext, useCallback, useContext, useMemo } from "react"
import { useQuery } from "@tanstack/react-query"

import { useAuthContext } from "./auth-context"
import { api } from "@/shared/lib/http"

interface PermissionsResponse {
  userId: string
  permissions: string[]
}

interface PermissionsContextValue {
  permissions: ReadonlySet<string>
  /** True while the signed-in user's permission set is still being resolved. */
  isLoading: boolean
  isError: boolean
}

const EMPTY: ReadonlySet<string> = new Set()

const PermissionsContext = createContext<PermissionsContextValue>({
  permissions: EMPTY,
  isLoading: false,
  isError: false
})

/**
 * Permission claims are resolved server-side and are not embedded in the access token,
 * so this provider fetches the current user's permission set once after sign-in
 * (GET /users/my-permissions) and exposes it to permission-gated navigation.
 */
export function PermissionsProvider({ children }: { children: React.ReactNode }) {
  const { isAuthenticated, isLoading: authLoading, user } = useAuthContext()

  const permissionsQuery = useQuery({
    queryKey: ["my-permissions", user?.id],
    queryFn: ({ signal }) => api.get<PermissionsResponse>("/users/my-permissions", signal),
    enabled: isAuthenticated,
    staleTime: 5 * 60_000
  })

  const value = useMemo<PermissionsContextValue>(
    () => ({
      permissions: permissionsQuery.data ? new Set(permissionsQuery.data.permissions) : EMPTY,
      isLoading: authLoading || (isAuthenticated && permissionsQuery.isPending),
      isError: permissionsQuery.isError
    }),
    [authLoading, isAuthenticated, permissionsQuery.data, permissionsQuery.isPending, permissionsQuery.isError]
  )

  return <PermissionsContext.Provider value={value}>{children}</PermissionsContext.Provider>
}

export function usePermissionState(): PermissionsContextValue {
  return useContext(PermissionsContext)
}

export function usePermissions(): (permission: string) => boolean {
  const { permissions } = useContext(PermissionsContext)

  return useCallback((permission: string) => permissions.has(permission), [permissions])
}
