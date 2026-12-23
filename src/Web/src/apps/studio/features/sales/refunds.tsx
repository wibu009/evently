import { useState } from "react"
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { Undo2 } from "lucide-react"
import { toast } from "sonner"

import { RefundHistory } from "@/shared/components/refund-history"
import { ErrorState, LoadingState } from "@/shared/components/states"
import { useI18n, type TranslationKey } from "@/shared/i18n"
import { currencyStep, refundTotal } from "@/shared/lib/currencies"
import { formatDateTime, formatMoney } from "@/shared/lib/format"
import { errorMessage } from "@/shared/lib/http"
import { cn } from "@/shared/lib/utils"
import { Button } from "@/shared/ui/button"
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/shared/ui/dialog"
import { Input } from "@/shared/ui/input"
import { Label } from "@/shared/ui/label"
import { Textarea } from "@/shared/ui/textarea"
import { refundsApi } from "../../shared/api"
import { useCurrentOrg, useOrg } from "../../shared/org-context"
import type { OrderRefunds, OrganizationOrder, RefundTask } from "../../shared/types"

/** The service that keeps the tickets hears of a money-only refund a moment later. */
const SETTLES_AFTER_MS = 3_000

function useRefreshSales() {
  const org = useCurrentOrg()
  const queryClient = useQueryClient()
  const refresh = () => {
    for (const key of ["org-orders", "revenue", "refund-tasks", "order-refunds"]) void queryClient.invalidateQueries({ queryKey: [key, org.id] })
  }
  return () => {
    refresh()
    window.setTimeout(refresh, SETTLES_AFTER_MS)
  }
}

export function RefundDialog({ order }: { order: OrganizationOrder }) {
  const { t } = useI18n()
  const [open, setOpen] = useState(false)

  return (
    <Dialog open={open} onOpenChange={setOpen}>
      <Button variant="ghost" size="sm" onClick={() => setOpen(true)}>
        <Undo2 /> {t("refunds.organizer.open")}
      </Button>
      <DialogContent className="max-h-[90dvh] overflow-y-auto sm:max-w-lg">
        <DialogHeader>
          <DialogTitle>{t("refunds.organizer.title", { name: order.buyerName })}</DialogTitle>
          <DialogDescription>{t("refunds.organizer.description")}</DialogDescription>
        </DialogHeader>
        {open && <RefundForm order={order} onDone={() => setOpen(false)} />}
      </DialogContent>
    </Dialog>
  )
}

function RefundForm({ order, onDone }: { order: OrganizationOrder; onDone: () => void }) {
  const org = useCurrentOrg()
  const details = useQuery({
    queryKey: ["order-refunds", org.id, order.orderId],
    queryFn: ({ signal }) => refundsApi.order(org.id, order.orderId, signal)
  })

  if (details.isPending) return <LoadingState rows={2} />
  if (details.isError) return <ErrorState error={details.error} onRetry={() => void details.refetch()} />

  return <RefundChoices details={details.data} onDone={onDone} />
}

function RefundChoices({ details, onDone }: { details: OrderRefunds; onDone: () => void }) {
  const { t } = useI18n()
  const org = useCurrentOrg()
  const refresh = useRefreshSales()
  const valid = details.tickets.filter((ticket) => !ticket.returned)
  const [mode, setMode] = useState<"tickets" | "amount">(details.ticketsIssued && valid.length > 0 ? "tickets" : "amount")
  const [chosen, setChosen] = useState<ReadonlySet<string>>(new Set())
  const [amount, setAmount] = useState("")
  const [reason, setReason] = useState("")
  const picked = valid.filter((ticket) => chosen.has(ticket.ticketId))
  const back = refundTotal(picked.map((ticket) => ticket.amount), details.refundable)
  const total = mode === "tickets" ? back.amount : Number(amount)
  const ready = !details.disputeOpen && (mode === "tickets" ? picked.length > 0 : total > 0 && total <= details.refundable)

  const refund = useMutation({
    mutationFn: async () => {
      if (mode === "tickets") await refundsApi.tickets(org.id, details.orderId, [...chosen], reason.trim() || undefined)
      else await refundsApi.amount(details.paymentId!, total)
    },
    onSuccess: () => {
      toast.success(t("refunds.organizer.sent"), { description: t("refunds.organizer.sentDesc") })
      refresh()
      onDone()
    },
    onError: (error) => toast.error(errorMessage(error))
  })

  const toggle = (id: string) =>
    setChosen((current) => {
      const next = new Set(current)
      if (!next.delete(id)) next.add(id)
      return next
    })

  return (
    <div className="space-y-4">
      {details.disputeOpen && <p className="rounded-md border-2 border-warning bg-warning/10 p-3 text-sm">{t("refunds.organizer.dispute")}</p>}

      <div className="grid grid-cols-2 gap-2" role="group" aria-label={t("refunds.organizer.modeLabel")}>
        {(["tickets", "amount"] as const).map((m) => (
          <button
            key={m}
            type="button"
            aria-pressed={mode === m}
            disabled={m === "tickets" ? valid.length === 0 : !details.paymentId || details.refundable <= 0}
            onClick={() => setMode(m)}
            className={cn("rounded-md border-2 px-3 py-2 text-sm font-semibold disabled:opacity-50", mode === m ? "border-border-strong bg-foreground text-background" : "border-border")}
          >
            {t(m === "tickets" ? "refunds.organizer.byTicket" : "refunds.organizer.byAmount")}
          </button>
        ))}
      </div>
      <p className="text-xs text-muted-foreground">{t(mode === "tickets" ? "refunds.organizer.byTicketHint" : "refunds.organizer.byAmountHint")}</p>

      {mode === "tickets" ? (
        <>
          <Button variant="outline" size="sm" onClick={() => setChosen(chosen.size === valid.length ? new Set() : new Set(valid.map((ticket) => ticket.ticketId)))}>
            {t(chosen.size === valid.length ? "refunds.organizer.selectNone" : "refunds.organizer.selectAll")}
          </Button>
          <ul className="space-y-2">
            {details.tickets.map((ticket) => {
              const notes: TranslationKey[] = [
                ...(ticket.returned ? (["refunds.organizer.returned"] as const) : []),
                ...(ticket.used ? (["refunds.organizer.used"] as const) : []),
                ...(ticket.transferred ? (["refunds.organizer.transferred"] as const) : [])
              ]
              return (
                <li key={ticket.ticketId}>
                  <label className={cn("flex items-start gap-3 rounded-md border-2 border-border p-3 text-sm", ticket.returned && "text-muted-foreground")}>
                    <input type="checkbox" className="mt-0.5 size-4 shrink-0" checked={chosen.has(ticket.ticketId)} disabled={ticket.returned} onChange={() => toggle(ticket.ticketId)} />
                    <span className="min-w-0 flex-1">
                      <span className="block truncate font-semibold">{ticket.ticketType}</span>
                      <span className="block truncate text-xs text-muted-foreground">{ticket.eventTitle}</span>
                      {notes.length > 0 && <span className="block text-xs">{notes.map((note) => t(note)).join(" · ")}</span>}
                    </span>
                    <span className="shrink-0 font-mono tabular-nums">{formatMoney(ticket.amount, details.currency)}</span>
                  </label>
                </li>
              )
            })}
          </ul>
          {back.reduced && <p className="text-sm">{t("refunds.partlyRefunded", { amount: formatMoney(details.refundable, details.currency) })}</p>}
          <div className="space-y-1.5">
            <Label htmlFor="organizer-refund-reason">{t("refunds.organizer.reason")}</Label>
            <Textarea id="organizer-refund-reason" maxLength={300} value={reason} onChange={(e) => setReason(e.target.value)} />
          </div>
        </>
      ) : (
        <div className="space-y-1.5">
          <Label htmlFor="refund-amount">{t("refunds.organizer.amount", { currency: details.currency, max: formatMoney(details.refundable, details.currency) })}</Label>
          <Input
            id="refund-amount"
            type="number"
            min={currencyStep(details.currency)}
            step={currencyStep(details.currency)}
            max={details.refundable}
            value={amount}
            onChange={(e) => setAmount(e.target.value)}
          />
        </div>
      )}

      {details.history.length > 0 && (
        <div className="border-t-2 border-border pt-4">
          <p className="label-micro mb-3">{t("refunds.title")}</p>
          <RefundHistory items={details.history} />
        </div>
      )}

      <DialogFooter>
        <Button variant="outline" onClick={onDone}>
          {t("refunds.cancel")}
        </Button>
        <Button variant="destructive" disabled={!ready || refund.isPending} onClick={() => refund.mutate()}>
          {refund.isPending ? t("refunds.working") : t("refunds.organizer.confirm", { amount: formatMoney(ready ? total : 0, details.currency) })}
        </Button>
      </DialogFooter>
    </div>
  )
}

/** What waits for the organizer: requests to answer, and refunds the gateway could not send. */
export function RefundTasks() {
  const { t } = useI18n()
  const org = useCurrentOrg()
  const tasks = useQuery({ queryKey: ["refund-tasks", org.id], queryFn: ({ signal }) => refundsApi.tasks(org.id, signal) })

  if (tasks.isPending) return null
  if (tasks.isError) return <ErrorState error={tasks.error} onRetry={() => void tasks.refetch()} />
  if (tasks.data.length === 0) return null

  return (
    <section className="mt-12" aria-labelledby="refund-tasks-heading">
      <h2 id="refund-tasks-heading" className="text-display text-3xl uppercase">
        {t("refunds.tasks.title")} <span className="text-muted-foreground">· {tasks.data.length}</span>
      </h2>
      <p className="mt-1 mb-4 max-w-2xl text-sm text-muted-foreground">{t("refunds.tasks.description")}</p>
      <ul className="grid gap-4 lg:grid-cols-2">
        {tasks.data.map((task) => (
          <RefundTaskCard key={task.refundId} task={task} />
        ))}
      </ul>
    </section>
  )
}

function RefundTaskCard({ task }: { task: RefundTask }) {
  const { t } = useI18n()
  const { can } = useOrg()
  const org = useCurrentOrg()
  const refresh = useRefreshSales()
  const [note, setNote] = useState("")
  const [declining, setDeclining] = useState(false)
  const manual = task.status === "SellerMustPay"
  const noteId = `refund-note-${task.refundId}`

  const act = useMutation({
    mutationFn: async (action: "approve" | "decline" | "settle") => {
      if (action === "approve") await refundsApi.approve(org.id, task.refundId)
      else if (action === "decline") await refundsApi.decline(org.id, task.refundId, note.trim())
      else await refundsApi.settle(task.paymentId!, task.refundId)
      return action
    },
    onSuccess: (action) => {
      toast.success(t(action === "approve" ? "refunds.tasks.approved" : action === "decline" ? "refunds.tasks.declined" : "refunds.tasks.settled"))
      refresh()
    },
    onError: (error) => {
      toast.error(errorMessage(error))
      refresh()
    }
  })

  return (
    <li className={cn("rounded-lg border-2 bg-card p-5", manual ? "border-warning" : "border-border-strong")}>
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div className="min-w-0">
          <p className="font-semibold break-words">{task.buyerName}</p>
          <p className="font-mono text-[11px] break-all text-muted-foreground">{task.buyerEmail}</p>
        </div>
        <p className="font-display text-2xl font-extrabold tabular-nums">{formatMoney(task.amount, task.currency)}</p>
      </div>
      <p className="mt-2 text-sm">
        {task.eventTitle}
        {task.tickets > 0 && ` · ${t("refunds.ticketCount", { count: task.tickets })}`} · {formatDateTime(task.createdAtUtc)}
      </p>
      {task.reason && <p className="mt-2 text-sm break-words">{t("refunds.reasonGiven", { reason: task.reason })}</p>}
      <p className="mt-2 text-xs text-muted-foreground">{t(manual ? "refunds.tasks.manualHint" : "refunds.tasks.requestHint")}</p>

      {can("ManageFinance") && (
        <div className="mt-4 space-y-3">
          {declining && (
            <div className="space-y-1.5">
              <Label htmlFor={noteId}>{t("refunds.tasks.note")}</Label>
              <Textarea id={noteId} maxLength={300} value={note} onChange={(e) => setNote(e.target.value)} />
            </div>
          )}
          <div className="flex flex-wrap gap-2">
            {manual ? (
              <Button size="sm" variant="volt" disabled={act.isPending || !task.paymentId} onClick={() => act.mutate("settle")}>
                {t("refunds.tasks.settle")}
              </Button>
            ) : declining ? (
              <>
                <Button size="sm" variant="destructive" disabled={act.isPending || !note.trim()} onClick={() => act.mutate("decline")}>
                  {t("refunds.tasks.sendDecline")}
                </Button>
                <Button size="sm" variant="outline" onClick={() => setDeclining(false)}>
                  {t("refunds.cancel")}
                </Button>
              </>
            ) : (
              <>
                <Button size="sm" variant="volt" disabled={act.isPending} onClick={() => act.mutate("approve")}>
                  {t("refunds.tasks.approve")}
                </Button>
                <Button size="sm" variant="outline" disabled={act.isPending} onClick={() => setDeclining(true)}>
                  {t("refunds.tasks.decline")}
                </Button>
              </>
            )}
          </div>
        </div>
      )}
    </li>
  )
}
