import { useState } from "react"
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { Undo2 } from "lucide-react"
import { toast } from "sonner"

import { RefundHistory, type RefundHistoryItem } from "@/shared/components/refund-history"
import { useI18n, type TranslationKey } from "@/shared/i18n"
import { refundTotal } from "@/shared/lib/currencies"
import { formatDateTime, formatMoney } from "@/shared/lib/format"
import { errorMessage } from "@/shared/lib/http"
import { cn } from "@/shared/lib/utils"
import { Button } from "@/shared/ui/button"
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/shared/ui/dialog"
import { Label } from "@/shared/ui/label"
import { Textarea } from "@/shared/ui/textarea"
import { ordersApi } from "./api"
import type { OrderResponse, RefundOptions, RefundOptionTicket } from "./types"

const POLL_MS = 5_000
/** A gateway that refuses is retried for days: nobody needs a live view of that. */
const POLL_FOR_MS = 2 * 60_000

const WHY: Record<string, TranslationKey> = {
  "OrderRefunds.TicketUsed": "refunds.why.used",
  "OrderRefunds.TicketTransferred": "refunds.why.transferred",
  "OrderRefunds.NoRefunds": "refunds.why.noRefunds",
  "OrderRefunds.TooLate": "refunds.why.tooLate"
}

const BLOCKED: Record<string, TranslationKey> = {
  "OrderRefunds.TicketsNotReady": "refunds.blocked.notReady",
  "OrderRefunds.DisputeOpen": "refunds.blocked.dispute",
  "OrderRefunds.RequestPending": "refunds.blocked.pending"
}

export function useRefundOptions(order: OrderResponse | undefined) {
  return useQuery({
    queryKey: ["order", order?.id, "refund-options", order?.status, order?.fulfillmentState],
    queryFn: ({ signal }) => ordersApi.refundOptions(order!.id, signal),
    // An expired order can still have a refund: the payment that arrived too late.
    enabled: order !== undefined && order.status !== "Pending",
    refetchInterval: (query) =>
      query.state.data?.history.some((r) => r.status === "Processing" && Date.now() - new Date(r.createdAtUtc).getTime() < POLL_FOR_MS) ? POLL_MS : false
  })
}

/** Everything that can go back is ticked already: for most people this is one click and done. */
export function RefundDialog({ order, options }: { order: OrderResponse; options: RefundOptions }) {
  const { t } = useI18n()
  const queryClient = useQueryClient()
  const returnable = options.tickets.filter((ticket) => ticket.decision !== "No")
  const [open, setOpen] = useState(false)
  const [skipped, setSkipped] = useState<ReadonlySet<string>>(new Set())
  const [reason, setReason] = useState("")
  const chosen = returnable.filter((ticket) => !skipped.has(ticket.ticketId))
  const { amount, reduced } = refundTotal(chosen.map((ticket) => ticket.amount), options.refundable)
  const needsAnswer = chosen.some((ticket) => ticket.decision === "OnRequest")

  const refund = useMutation({
    mutationFn: () => ordersApi.refund(order.id, chosen.map((ticket) => ticket.ticketId), reason.trim() || undefined),
    onSuccess: (result) => {
      toast.success(t(result.status === "Requested" ? "refunds.buyer.requested" : "refunds.buyer.started"), {
        description: t(result.status === "Requested" ? "refunds.buyer.requestedDesc" : "refunds.buyer.startedDesc")
      })
      setOpen(false)
      setReason("")
      setSkipped(new Set())
    },
    onError: (error) => toast.error(errorMessage(error)),
    onSettled: () => {
      void queryClient.invalidateQueries({ queryKey: ["order", order.id] })
      void queryClient.invalidateQueries({ queryKey: ["orders"] })
      void queryClient.invalidateQueries({ queryKey: ["tickets"] })
    }
  })

  if (options.blocked || returnable.length === 0) return null

  const toggle = (id: string) =>
    setSkipped((current) => {
      const next = new Set(current)
      if (!next.delete(id)) next.add(id)
      return next
    })

  return (
    <Dialog open={open} onOpenChange={setOpen}>
      <Button variant="outline" size="sm" onClick={() => setOpen(true)}>
        <Undo2 /> {t(returnable.every((ticket) => ticket.decision === "OnRequest") ? "refunds.buyer.ask" : "refunds.buyer.open")}
      </Button>
      <DialogContent className="max-h-[90dvh] overflow-y-auto sm:max-w-md">
        <DialogHeader>
          <DialogTitle className="font-display text-2xl font-extrabold tracking-tight">{t("refunds.buyer.title")}</DialogTitle>
          <DialogDescription className="leading-relaxed">{t(needsAnswer ? "refunds.buyer.needsAnswer" : "refunds.buyer.automatic")}</DialogDescription>
        </DialogHeader>
        <ul className="space-y-2">
          {options.tickets.map((ticket) => (
            <TicketChoice key={ticket.ticketId} ticket={ticket} currency={options.currency} checked={ticket.decision !== "No" && !skipped.has(ticket.ticketId)} onToggle={() => toggle(ticket.ticketId)} />
          ))}
        </ul>
        {reduced && <p className="text-sm">{t("refunds.partlyRefunded", { amount: formatMoney(options.refundable, options.currency) })}</p>}
        <div className="space-y-1.5">
          <Label htmlFor="refund-reason">{t("refunds.buyer.reason")}</Label>
          <Textarea id="refund-reason" maxLength={300} value={reason} onChange={(e) => setReason(e.target.value)} />
        </div>
        <DialogFooter className="gap-2">
          <Button variant="outline" onClick={() => setOpen(false)}>
            {t("refunds.buyer.keep")}
          </Button>
          <Button variant="destructive" disabled={chosen.length === 0 || refund.isPending} onClick={() => refund.mutate()}>
            {refund.isPending ? t("refunds.working") : t(needsAnswer ? "refunds.buyer.send" : "refunds.buyer.confirm", { amount: formatMoney(amount, options.currency) })}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  )
}

function TicketChoice({ ticket, currency, checked, onToggle }: { ticket: RefundOptionTicket; currency: string; checked: boolean; onToggle: () => void }) {
  const { t } = useI18n()
  const possible = ticket.decision !== "No"

  return (
    <li>
      <label className={cn("flex items-start gap-3 rounded-md border-2 border-border p-3 text-sm", possible ? "cursor-pointer" : "text-muted-foreground")}>
        <input type="checkbox" className="mt-0.5 size-4 shrink-0" checked={checked} disabled={!possible} onChange={onToggle} />
        <span className="min-w-0 flex-1">
          <span className="block truncate font-semibold">{ticket.ticketType}</span>
          <span className="block truncate text-xs text-muted-foreground">{ticket.eventTitle}</span>
          <span className="mt-0.5 block text-xs">
            {ticket.decision === "No"
              ? t(WHY[ticket.why ?? ""] ?? "refunds.why.tooLate")
              : ticket.decision === "OnRequest"
                ? t("refunds.buyer.organizerDecides")
                : ticket.automaticUntilUtc && t("refunds.buyer.automaticUntil", { at: formatDateTime(ticket.automaticUntilUtc) })}
          </span>
        </span>
        <span className="shrink-0 font-mono tabular-nums">{formatMoney(ticket.amount, currency)}</span>
      </label>
    </li>
  )
}

/** Where each refund stands and, when the gateway could not send it, who owes the money. */
export function RefundStatus({ options }: { options: RefundOptions }) {
  const { t } = useI18n()
  const blocked = options.blocked ? BLOCKED[options.blocked] : undefined
  if (options.history.length === 0 && !blocked) return null

  const explain = (item: RefundHistoryItem) => {
    if (item.status === "Processing") return t("refunds.buyer.processingHint")
    if (item.status === "Completed" && item.amount > 0) return t("refunds.buyer.completedHint")
    if (item.status !== "SellerMustPay") return null
    return options.sellerName && options.sellerContact
      ? t("refunds.buyer.sellerPays", { seller: options.sellerName, contact: options.sellerContact })
      : t("refunds.buyer.sellerPaysUnknown")
  }

  return (
    <section className="rounded-lg border-2 border-border-strong bg-card" aria-labelledby="refunds-heading">
      <h2 id="refunds-heading" className="border-b-2 border-border-strong p-5 font-display text-2xl font-extrabold tracking-tight uppercase">
        {t("refunds.title")}
      </h2>
      <div className="space-y-4 p-5">
        {blocked && <p className="text-sm leading-relaxed">{t(blocked)}</p>}
        {options.history.length > 0 && <RefundHistory items={options.history} explain={explain} />}
      </div>
    </section>
  )
}
