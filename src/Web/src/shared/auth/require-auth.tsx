import { useEffect, useRef } from "react"
import { Link, Outlet, useLocation } from "react-router"
import { LockKeyhole, ShieldX } from "lucide-react"

import { useAuthContext } from "./auth-context"
import { usePermissionState } from "./permissions"
import { useI18n } from "@/shared/i18n"
import { Button } from "@/shared/ui/button"
import { Spinner } from "@/shared/ui/spinner"
function CenteredState({ children }: { children: React.ReactNode }) {
  return <div className="flex min-h-[60svh] flex-col items-center justify-center gap-4 px-4 text-center">{children}</div>
}

/**
 * Gate for signed-in routes. An anonymous visitor is sent straight to the
 * Keycloak sign-in page and comes back to the exact URL they asked for.
 */
export function RequireAuth() {
  const { t } = useI18n()
  const { isLoading, isAuthenticated, login } = useAuthContext()
  const location = useLocation()
  const redirected = useRef(false)
  const from = location.pathname + location.search

  useEffect(() => {
    if (!isLoading && !isAuthenticated && !redirected.current) {
      redirected.current = true
      void login(from)
    }
  }, [isLoading, isAuthenticated, login, from])

  if (isLoading) {
    return (
      <CenteredState>
        <Spinner className="size-7 text-primary" />
      </CenteredState>
    )
  }

  if (!isAuthenticated) {
    return (
      <CenteredState>
        <span className="flex size-12 items-center justify-center rounded-full border-2 border-foreground">
          <LockKeyhole className="size-5" />
        </span>
        <p className="font-display text-2xl font-extrabold tracking-tight">{t("auth.taking")}</p>
        <p className="max-w-sm text-sm text-muted-foreground">{t("auth.members")}</p>
        <Button onClick={() => void login(from)}>{t("auth.continue")}</Button>
      </CenteredState>
    )
  }

  return <Outlet />
}

export function RequirePermission({ permission, children }: { permission: string | string[]; children: React.ReactNode }) {
  const { t } = useI18n()
  const { permissions, isLoading, isError } = usePermissionState()
  const required = Array.isArray(permission) ? permission : [permission]

  if (isLoading) {
    return (
      <CenteredState>
        <Spinner className="size-7 text-primary" />
      </CenteredState>
    )
  }

  if (isError || !required.some((p) => permissions.has(p))) {
    return (
      <CenteredState>
        <span className="flex size-12 items-center justify-center rounded-full border-2 border-foreground">
          <ShieldX className="size-5" />
        </span>
        <p className="font-display text-5xl font-extrabold tracking-tighter">403</p>
        <p className="max-w-sm text-sm text-muted-foreground">
          {isError
            ? t("auth.permissions")
            : t("auth.noAccess")}
        </p>
        <Button asChild variant="outline">
          <Link to="/">{t("auth.back")}</Link>
        </Button>
      </CenteredState>
    )
  }

  return children
}
