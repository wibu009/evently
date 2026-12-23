import { useEffect, useRef, useState } from "react"
import { useNavigate } from "react-router"
import { XCircle } from "lucide-react"

import { completeSignIn, redirectToSignIn } from "../session"
import { useI18n, type TranslationKey } from "@/shared/i18n"
import { Button } from "@/shared/ui/button"
import { Spinner } from "@/shared/ui/spinner"
/** The Keycloak authorization-code callback error keys users may actually hit. */
const friendlyMessages: Record<string, TranslationKey> = {
  access_denied: "auth.canceled",
  login_required: "auth.ended",
  interaction_required: "auth.mfa",
  temporarily_unavailable: "auth.busy"
}

/**
 * Authorization Code + PKCE callback: oidc-client-ts exchanges the code against
 * Keycloak's token endpoint, then we return the user to wherever the flow started.
 */
export function AuthCallbackPage() {
  const { t } = useI18n()
  const navigate = useNavigate()
  const [error, setError] = useState<TranslationKey | null>(null)
  const started = useRef(false)

  useEffect(() => {
    if (started.current) {
      return
    }

    started.current = true

    // A callback URL without code/state (refresh, bookmark) has nothing to exchange.
    const params = new URLSearchParams(window.location.search)
    if (!params.has("code") && !params.has("error")) {
      void navigate("/", { replace: true })
      return
    }

    void completeSignIn()
      .then(({ from }) => navigate(from, { replace: true }))
      .catch((unknown: unknown) => {
        const code = params.get("error") ?? (unknown as { error?: string } | null)?.error ?? null
        setError((code && friendlyMessages[code]) || "auth.notCompleted")
      })
  }, [navigate])

  return (
    <div className="flex min-h-[70svh] items-center justify-center px-4">
      <div className="ticket-edge w-full max-w-md bg-card p-8 text-center">
        {error === null ? (
          <div className="flex flex-col items-center gap-3">
            <Spinner className="size-8 text-primary" />
            <p className="font-display text-xl font-extrabold tracking-tight">{t("auth.signingIn")}</p>
            <p className="text-sm text-muted-foreground">{t("auth.finishing")}</p>
          </div>
        ) : (
          <div className="flex flex-col items-center gap-3">
            <XCircle className="size-10 text-destructive" />
            <p className="font-display text-xl font-extrabold tracking-tight">{t("auth.failed")}</p>
            <p className="text-sm leading-relaxed text-muted-foreground">{t(error)}</p>
            <div className="mt-2 flex gap-2">
              <Button variant="outline" onClick={() => void navigate("/", { replace: true })}>
                {t("nav.home")}
              </Button>
              <Button onClick={() => void redirectToSignIn("/")}>{t("common.tryAgain")}</Button>
            </div>
          </div>
        )}
      </div>
    </div>
  )
}
