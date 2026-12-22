import { useState } from "react"
import { useMutation } from "@tanstack/react-query"
import { ShieldAlert } from "lucide-react"
import { toast } from "sonner"

import { leaveSignedOut } from "@/shared/auth"
import { useI18n } from "@/shared/i18n"
import { errorMessage } from "@/shared/lib/http"
import { Button } from "@/shared/ui/button"
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/shared/ui/dialog"
import { usersApi } from "./api"

/** One button for "somebody is in my account": no codes, no forms; the way back in is a link in the owner's mailbox. */
export function SecureAccount({ email }: { email: string }) {
  const { t } = useI18n()
  const [open, setOpen] = useState(false)
  const lock = useMutation({
    mutationFn: usersApi.secureMyAccount,
    onError: (error) => toast.error(errorMessage(error))
  })

  const close = (next: boolean) => {
    if (lock.isPending) return
    if (lock.isSuccess) {
      // The server already ended this session; drop the local copy and start over on the home page.
      void leaveSignedOut()
      return
    }
    setOpen(next)
  }

  return (
    <div className="rounded-lg border-2 border-destructive/60 p-5">
      <p className="flex items-center gap-2 font-semibold">
        <ShieldAlert className="size-4 text-destructive" /> {t("customer.lockTitle")}
      </p>
      <p className="mt-2 text-sm text-muted-foreground">{t("customer.lockDesc")}</p>
      <Button variant="destructive" size="sm" className="mt-4" onClick={() => setOpen(true)}>
        {t("customer.lockButton")}
      </Button>

      <Dialog open={open} onOpenChange={close}>
        <DialogContent className="sm:max-w-md">
          <DialogHeader>
            <DialogTitle>{t(lock.isSuccess ? "customer.lockDoneTitle" : "customer.lockConfirmTitle")}</DialogTitle>
            <DialogDescription className="leading-relaxed">
              {lock.isSuccess
                ? t(lock.data.emailSent ? "customer.lockDoneDesc" : "customer.lockDoneNoEmail", { email })
                : t("customer.lockConfirmDesc", { email })}
            </DialogDescription>
          </DialogHeader>
          <DialogFooter className="flex-col gap-2 sm:flex-row">
            {lock.isSuccess ? (
              <Button onClick={() => close(false)}>{t("customer.lockDoneButton")}</Button>
            ) : (
              <>
                <Button variant="outline" disabled={lock.isPending} onClick={() => close(false)}>
                  {t("customer.lockCancel")}
                </Button>
                <Button variant="destructive" disabled={lock.isPending} onClick={() => lock.mutate()}>
                  {t(lock.isPending ? "customer.lockWorking" : "customer.lockButton")}
                </Button>
              </>
            )}
          </DialogFooter>
        </DialogContent>
      </Dialog>
    </div>
  )
}
