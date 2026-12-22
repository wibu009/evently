import { useCallback, useState } from "react"
import { LogIn, Ticket } from "lucide-react"

import { useAuthContext } from "./auth-context"
import { useI18n } from "@/shared/i18n"
import { Button } from "@/shared/ui/button"
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/shared/ui/dialog"
/**
 * Guards an action behind authentication. When the visitor is anonymous,
 * a branded sign-in prompt opens instead of firing the request into a 401.
 * Signing in redirects to Keycloak and the callback route returns the user
 * to the page they came from.
 */
export function useSignInPrompt() {
  const { login, register, isAuthenticated } = useAuthContext()
  const { t } = useI18n()
  const [open, setOpen] = useState(false)

  const requireAuth = useCallback(
    (action: () => void) => {
      if (isAuthenticated) {
        action()
      } else {
        setOpen(true)
      }
    },
    [isAuthenticated]
  )

  const prompt = (
    <Dialog open={open} onOpenChange={setOpen}>
      <DialogContent className="sm:max-w-md">
        <DialogHeader className="items-center text-center sm:text-center">
          <div className="mx-auto mb-3 flex size-14 -rotate-6 items-center justify-center rounded-md border-2 border-ink bg-volt text-volt-ink shadow-[3px_3px_0_0_var(--ink)]">
            <Ticket className="size-6" />
          </div>
          <DialogTitle className="font-display text-3xl font-extrabold tracking-tight uppercase">{t("customer.authPromptTitle")}</DialogTitle>
          <DialogDescription className="leading-relaxed">
            {t("customer.authPromptDesc")}
          </DialogDescription>
        </DialogHeader>
        <DialogFooter className="mt-2 grid grid-cols-2 gap-2 sm:grid-cols-2">
          <Button
            variant="outline"
            size="lg"
            onClick={() => {
              setOpen(false)
              void register()
            }}
          >
            {t("common.joinFree")}
          </Button>
          <Button
            variant="volt"
            size="lg"
            onClick={() => {
              setOpen(false)
              void login()
            }}
          >
            <LogIn /> {t("common.signIn")}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  )

  return { requireAuth, prompt }
}
