import { useEffect, useRef, useState } from "react"
import { useNavigate } from "react-router"
import { XCircle } from "lucide-react"

import { completeSignIn, redirectToSignIn } from "../session"
import { Button } from "@/shared/ui/button"
import { Spinner } from "@/shared/ui/spinner"
/** The Keycloak authorization-code callback error keys users may actually hit. */
const friendlyMessages: Record<string, string> = {
  access_denied: "Sign-in was canceled. You can try again at any time.",
  login_required: "Your sign-in session ended — start again to continue.",
  interaction_required: "Multi-factor authentication is required — start again to continue.",
  temporarily_unavailable: "Evently Identity is busy right now. Try again in a moment."
}

/**
 * Authorization Code + PKCE callback: oidc-client-ts exchanges the code against
 * Keycloak's token endpoint, then we return the user to wherever the flow started.
 */
export function AuthCallbackPage() {
  const navigate = useNavigate()
  const [error, setError] = useState<string | null>(null)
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
        setError(code && friendlyMessages[code] ? friendlyMessages[code] : "Sign-in could not be completed. Please try again.")
      })
  }, [navigate])

  return (
    <div className="flex min-h-[70svh] items-center justify-center px-4">
      <div className="ticket-edge w-full max-w-md bg-card p-8 text-center">
        {error === null ? (
          <div className="flex flex-col items-center gap-3">
            <Spinner className="size-8 text-primary" />
            <p className="font-display text-xl font-extrabold tracking-tight">Signing you in…</p>
            <p className="text-sm text-muted-foreground">Finishing the secure handshake with Evently Identity.</p>
          </div>
        ) : (
          <div className="flex flex-col items-center gap-3">
            <XCircle className="size-10 text-destructive" />
            <p className="font-display text-xl font-extrabold tracking-tight">Sign-in failed</p>
            <p className="text-sm leading-relaxed text-muted-foreground">{error}</p>
            <div className="mt-2 flex gap-2">
              <Button variant="outline" onClick={() => void navigate("/", { replace: true })}>
                Home
              </Button>
              <Button onClick={() => void redirectToSignIn("/")}>Try again</Button>
            </div>
          </div>
        )}
      </div>
    </div>
  )
}
