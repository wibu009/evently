import { useId, useState } from "react"
import { useMutation, useQueryClient } from "@tanstack/react-query"
import { toast } from "sonner"
import { Download, Eye } from "lucide-react"

import { useI18n } from "@/shared/i18n"
import { ApiError, errorMessage } from "@/shared/lib/http"
import { Button } from "@/shared/ui/button"
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle, DialogTrigger } from "@/shared/ui/dialog"
import { Label } from "@/shared/ui/label"
import { Textarea } from "@/shared/ui/textarea"
import { consoleApi, type ExportTarget } from "../api"

const MIN_REASON = 10
const MAX_REASON = 500

/** Asks why before anything sensitive happens. The API demands the same reason and writes it into the security log. */
export function ReasonDialog({
  trigger,
  title,
  description,
  confirmLabel,
  destructive = false,
  pending,
  onConfirm,
  open,
  onOpenChange,
  children
}: {
  trigger: React.ReactNode
  title: string
  description: string
  confirmLabel: string
  destructive?: boolean
  pending: boolean
  onConfirm: (reason: string) => void
  open: boolean
  onOpenChange: (open: boolean) => void
  children?: React.ReactNode
}) {
  const { t } = useI18n()
  const id = useId()
  const [reason, setReason] = useState("")
  const change = (next: boolean) => {
    if (!next) setReason("")
    onOpenChange(next)
  }

  return (
    <Dialog open={open} onOpenChange={change}>
      <DialogTrigger asChild>{trigger}</DialogTrigger>
      <DialogContent className="sm:max-w-lg">
        <DialogHeader>
          <DialogTitle className="font-display text-2xl font-extrabold">{title}</DialogTitle>
          <DialogDescription>{description}</DialogDescription>
        </DialogHeader>
        {children}
        <div>
          <Label htmlFor={id}>{t("console.access.reason")}</Label>
          <Textarea id={id} rows={3} maxLength={MAX_REASON} value={reason} onChange={(e) => setReason(e.target.value)} className="mt-1" />
          <p className="mt-1 text-xs text-muted-foreground">{t("console.access.reasonHint")}</p>
        </div>
        <DialogFooter className="gap-2">
          <Button variant="outline" onClick={() => change(false)}>
            {t("common.cancel")}
          </Button>
          <Button variant={destructive ? "destructive" : "default"} disabled={pending || reason.trim().length < MIN_REASON} onClick={() => onConfirm(reason)}>
            {confirmLabel}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  )
}

/** Shows one masked record in full. The value lives only in this component: closing the page forgets it. */
export function RevealButton<T>({ reveal, children }: { reveal: (reason: string) => Promise<T>; children: (value: T) => React.ReactNode }) {
  const { t } = useI18n()
  const queryClient = useQueryClient()
  const [open, setOpen] = useState(false)
  const show = useMutation({
    mutationFn: reveal,
    onSuccess: () => {
      setOpen(false)
      void queryClient.invalidateQueries({ queryKey: ["console-security"] })
    },
    onError: (error) => toast.error(errorMessage(error))
  })

  if (show.data !== undefined) {
    return <>{children(show.data)}</>
  }

  return (
    <ReasonDialog
      open={open}
      onOpenChange={setOpen}
      trigger={
        <Button variant="ghost" size="sm" className="h-7 px-2 text-xs">
          <Eye className="size-3.5" /> {t("console.access.reveal")}
        </Button>
      }
      title={t("console.access.revealTitle")}
      description={t("console.access.revealDescription")}
      confirmLabel={t("console.access.reveal")}
      pending={show.isPending}
      onConfirm={(reason) => show.mutate(reason)}
    />
  )
}

/**
 * Downloads a file with personal data. When the API answers that nobody approved it yet, the same dialog sends the request
 * to a colleague; once they approve, the download works one time.
 */
export function ExportButton({ label, target, download }: { label: string; target: ExportTarget; download: (reason: string) => Promise<void> }) {
  const { t } = useI18n()
  const queryClient = useQueryClient()
  const [open, setOpen] = useState(false)
  const run = useMutation({
    mutationFn: async (reason: string): Promise<"downloaded" | "requested"> => {
      try {
        await download(reason)
        return "downloaded"
      } catch (error) {
        if (error instanceof ApiError && error.title === "Console.ApprovalRequired") {
          await consoleApi.requestExport(target, reason)
          return "requested"
        }
        throw error
      }
    },
    onSuccess: (outcome) => {
      setOpen(false)
      toast.success(t(outcome === "downloaded" ? "console.access.downloaded" : "console.access.requested"))
    },
    onError: (error) => toast.error(errorMessage(error)),
    onSettled: () => void queryClient.invalidateQueries({ queryKey: ["console-security"] })
  })

  return (
    <ReasonDialog
      open={open}
      onOpenChange={setOpen}
      trigger={
        <Button variant="outline" size="sm">
          <Download /> {label}
        </Button>
      }
      title={label}
      description={t("console.access.exportDescription")}
      confirmLabel={t("console.access.export")}
      pending={run.isPending}
      onConfirm={(reason) => run.mutate(reason)}
    />
  )
}
