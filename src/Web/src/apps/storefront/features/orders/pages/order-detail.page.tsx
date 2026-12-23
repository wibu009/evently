import { useEffect, useState } from "react"
import { Link, useParams } from "react-router"
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { toast } from "sonner"
import { ArrowLeft, Check, CircleDashed, Loader2, ReceiptText, Timer, X } from "lucide-react"

import { useTicketTypeInfo } from "@/apps/storefront/features/catalog"
import { PaymentPanel } from "@/apps/storefront/features/checkout"
import { TicketPass, ticketsApi } from "@/apps/storefront/features/tickets"
import { ErrorState, LoadingState, StatusBadge, SummaryRow } from "@/shared/components/states"
import { formatDateTime, formatMoney } from "@/shared/lib/format"
import { errorMessage } from "@/shared/lib/http"
import { cn } from "@/shared/lib/utils"
import { Button } from "@/shared/ui/button"
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle, DialogTrigger } from "@/shared/ui/dialog"
import { Textarea } from "@/shared/ui/textarea"
import { ordersApi } from "../api"
import { RefundDialog, RefundStatus, useRefundOptions } from "../refunds"
import type { FulfillmentState, OrderResponse } from "../types"

const POLL_MS = 2_500

/** Saga states in which something is still happening server-side. */
const IN_FLIGHT: ReadonlySet<string> = new Set<FulfillmentState>(["AwaitingPayment", "Releasing", "Paid", "Refunding"])

type StepState = "done" | "active" | "failed" | "todo"

interface Step {
  label: string
  detail: string
  state: StepState
}

/** The three customer-facing milestones, derived from the saga's state. */
function stepsFor(order: OrderResponse, ticketCount: number): Step[] {
  const state = order.fulfillmentState ?? (order.status === "Pending" ? "AwaitingPayment" : order.status)
  const attempts = order.payment?.failedAttempts ?? 0

  const payment: Step = (() => {
    switch (state) {
      case "AwaitingPayment":
        return { label: "Payment", detail: attempts > 0 ? `${attempts} declined — still open` : "Waiting for you", state: "active" }
      case "Releasing":
        return { label: "Payment", detail: "Closing the payment window…", state: "active" }
      case "Expired":
        return { label: "Expired", detail: "Not paid in time — seats released", state: "failed" }
      case "Canceled":
        return { label: "Canceled", detail: "Seats released back to sale", state: "failed" }
      default:
        return { label: "Paid", detail: "Payment confirmed", state: "done" }
    }
  })()

  const tickets: Step = (() => {
    switch (state) {
      case "Paid":
        return { label: "Tickets", detail: "Issuing…", state: "active" }
      case "Fulfilled":
        return { label: "Tickets", detail: `${ticketCount} ready to scan`, state: "done" }
      case "Refunding":
        return { label: "Refunding", detail: "Money on its way back", state: "active" }
      case "Refunded":
        return { label: "Refunded", detail: "Refunded, tickets voided", state: "failed" }
      default:
        return { label: "Tickets", detail: "After payment", state: "todo" }
    }
  })()

  return [{ label: "Reserved", detail: "Seats locked for you", state: "done" }, payment, tickets]
}

function Countdown({ deadlineUtc }: { deadlineUtc: string }) {
  const deadline = new Date(deadlineUtc).getTime()
  const [now, setNow] = useState(() => Date.now())

  useEffect(() => {
    const id = window.setInterval(() => setNow(Date.now()), 1000)
    return () => window.clearInterval(id)
  }, [])

  const left = Math.max(0, deadline - now)
  const minutes = Math.floor(left / 60_000)
  const seconds = Math.floor((left % 60_000) / 1000)

  return (
    <span className={cn("font-mono tabular-nums", left < 120_000 && "text-destructive")}>
      {String(minutes).padStart(2, "0")}:{String(seconds).padStart(2, "0")}
    </span>
  )
}

function StepList({ steps }: { steps: Step[] }) {
  return (
    <ol className="grid gap-3 sm:grid-cols-3" aria-label="Order progress">
      {steps.map((step, i) => (
        <li
          key={`${step.label}-${i}`}
          className={cn(
            "flex items-start gap-3 rounded-lg border-2 p-4",
            step.state === "done" && "border-border-strong bg-card",
            step.state === "active" && "border-warning bg-warning/5",
            step.state === "failed" && "border-destructive/60 bg-destructive/5",
            step.state === "todo" && "border-dashed border-border text-muted-foreground"
          )}
        >
          <span
            className={cn(
              "flex size-8 shrink-0 items-center justify-center rounded-full border-2",
              step.state === "done" && "border-ink bg-volt text-volt-ink",
              step.state === "active" && "border-warning text-warning",
              step.state === "failed" && "border-destructive bg-destructive text-destructive-foreground",
              step.state === "todo" && "border-border"
            )}
          >
            {step.state === "done" ? (
              <Check className="size-4" />
            ) : step.state === "active" ? (
              <Loader2 className="size-4 animate-spin" />
            ) : step.state === "failed" ? (
              <X className="size-4" />
            ) : (
              <CircleDashed className="size-4" />
            )}
          </span>
          <div>
            <p className="font-mono text-[10px] tracking-widest text-muted-foreground">STEP {i + 1}</p>
            <p className="font-display text-lg font-extrabold tracking-tight">{step.label}</p>
            <p className="text-xs text-muted-foreground">{step.detail}</p>
          </div>
        </li>
      ))}
    </ol>
  )
}

function CancelDialog({ order }: { order: OrderResponse }) {
  const queryClient = useQueryClient()
  const [open, setOpen] = useState(false)
  const [reason, setReason] = useState("")

  const cancel = useMutation({
    mutationFn: () => ordersApi.cancel(order.id, reason.trim() || undefined),
    onSuccess: () => {
      toast.success("Cancellation requested", { description: "Your seats are being released." })
      setOpen(false)
      setReason("")
      void queryClient.invalidateQueries({ queryKey: ["order", order.id] })
      void queryClient.invalidateQueries({ queryKey: ["orders"] })
    },
    onError: (error) => toast.error(errorMessage(error, "Could not cancel the order"))
  })

  return (
    <Dialog open={open} onOpenChange={setOpen}>
      <DialogTrigger asChild>
        <Button variant="outline" size="sm">
          Cancel order
        </Button>
      </DialogTrigger>
      <DialogContent className="sm:max-w-md">
        <DialogHeader>
          <DialogTitle className="font-display text-2xl font-extrabold tracking-tight">Cancel this order?</DialogTitle>
          <DialogDescription className="leading-relaxed">
            Your reserved seats are released and the payment window closes. This can’t be undone.
          </DialogDescription>
        </DialogHeader>
        <Textarea placeholder="Reason (optional)" maxLength={300} value={reason} onChange={(e) => setReason(e.target.value)} />
        <DialogFooter className="gap-2">
          <Button variant="outline" onClick={() => setOpen(false)}>
            Keep it
          </Button>
          <Button variant="destructive" disabled={cancel.isPending} onClick={() => cancel.mutate()}>
            {cancel.isPending ? "Working…" : "Cancel order"}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  )
}

export function OrderDetailPage() {
  const { orderId = "" } = useParams()

  // The fulfilment saga runs server-side; poll while it still has work to do.
  const orderQuery = useQuery({
    queryKey: ["order", orderId],
    queryFn: ({ signal }) => ordersApi.get(orderId, signal),
    refetchInterval: (query) => {
      const order = query.state.data
      if (!order) return false
      const state = order.fulfillmentState ?? (order.status === "Pending" ? "AwaitingPayment" : null)
      return state && IN_FLIGHT.has(state) ? POLL_MS : false
    }
  })

  const order = orderQuery.data
  const ticketsQuery = useQuery({
    queryKey: ["tickets", "order", orderId, order?.fulfillmentState],
    queryFn: ({ signal }) => ticketsApi.forOrder(orderId, signal),
    enabled: order !== undefined && order.status !== "Pending"
  })

  const refundOptions = useRefundOptions(order).data

  const orderItems = order?.orderItems ?? []
  const tickets = ticketsQuery.data ?? []
  const { lookup } = useTicketTypeInfo(
    [...orderItems.map((i) => i.ticketTypeId), ...tickets.map((t) => t.ticketTypeId)],
    Object.fromEntries(tickets.map((t) => [t.ticketTypeId, t.eventId]))
  )

  if (orderQuery.isPending) return <LoadingState rows={2} />
  if (orderQuery.isError || !order) return <ErrorState error={orderQuery.error} onRetry={() => void orderQuery.refetch()} />

  const awaitingPayment = order.status === "Pending" && (order.fulfillmentState ?? "AwaitingPayment") === "AwaitingPayment"
  const net = order.totalPrice - order.discountAmount
  const allVoided = order.status === "Refunded" || order.fulfillmentState === "Refunding"
  // The refund options only list tickets that still work.
  const isVoided = (ticketId: string) =>
    allVoided || (order.status === "Paid" && refundOptions !== undefined && !refundOptions.tickets.some((t) => t.ticketId === ticketId))
  const steps = stepsFor(order, tickets.filter((t) => !isVoided(t.id)).length)

  return (
    <div>
      <Button asChild variant="ghost" size="sm" className="mb-6 -ml-2">
        <Link to="/orders">
          <ArrowLeft /> All orders
        </Link>
      </Button>

      <header className="animate-rise flex flex-col gap-6 border-b-2 border-border-strong pb-8 sm:flex-row sm:items-end sm:justify-between">
        <div className="min-w-0">
          <p className="label-micro flex flex-wrap items-center gap-2">
            Order <span className="text-foreground">#{order.id.slice(-8).toUpperCase()}</span> · {formatDateTime(order.createdAtUtc)}
          </p>
          <p className="text-mega mt-3 tabular-nums">{formatMoney(net, order.currency)}</p>
        </div>
        <div className="flex flex-wrap items-center gap-3">
          <StatusBadge status={order.status} className="text-xs" />
          {(order.status === "Paid" || order.status === "Refunded") && (
            <Button asChild variant="outline" size="sm">
              <Link to={`/orders/${order.id}/receipt`}>
                <ReceiptText /> Receipt
              </Link>
            </Button>
          )}
          {order.status === "Pending" && <CancelDialog order={order} />}
          {order.status === "Paid" && refundOptions && <RefundDialog order={order} options={refundOptions} />}
        </div>
      </header>

      {awaitingPayment && order.paymentDueUtc && (
        <p className="mt-6 flex flex-wrap items-center gap-2 rounded-lg border-2 border-warning/60 bg-warning/10 px-5 py-4 text-sm font-semibold">
          <Timer className="size-4 text-warning" /> Your seats are held for <Countdown deadlineUtc={order.paymentDueUtc} /> — pay before the timer runs out.
        </p>
      )}

      <div className="mt-8">
        <StepList steps={steps} />
      </div>

      <div className="mt-10 grid gap-8 lg:grid-cols-[minmax(0,1fr)_24rem] lg:gap-12">
        <section className="min-w-0">
          <h2 className="text-display mb-5 border-b-2 border-border-strong pb-4 text-3xl uppercase">
            Tickets <span className="text-muted-foreground">· {tickets.length}</span>
          </h2>
          {order.status === "Pending" ? (
            <p className="rounded-lg border-2 border-dashed p-10 text-center text-sm leading-relaxed text-muted-foreground">
              Your tickets are issued the moment the payment clears.
            </p>
          ) : ticketsQuery.isPending ? (
            <LoadingState rows={2} className="lg:grid-cols-2" />
          ) : tickets.length > 0 ? (
            <div className="grid gap-5 sm:grid-cols-2">
              {tickets.map((ticket, i) => {
                const info = lookup(ticket.ticketTypeId)
                return (
                  <TicketPass
                    key={ticket.id}
                    code={ticket.code}
                    codeVisibleFromUtc={ticket.codeVisibleFromUtc}
                    ticketTypeName={info.name}
                    event={info.event}
                    voided={isVoided(ticket.id)}
                    className="animate-rise"
                    style={{ animationDelay: `${Math.min(i, 6) * 60}ms` }}
                  />
                )
              })}
            </div>
          ) : (
            <p className="rounded-lg border-2 border-dashed p-10 text-center text-sm leading-relaxed text-muted-foreground">
              {order.fulfillmentState === "Paid" ? "Issuing your tickets — this takes a few seconds." : "No tickets were issued for this order."}
            </p>
          )}
        </section>

        <aside className="space-y-6 lg:sticky lg:top-24 lg:self-start">
          {awaitingPayment && <PaymentPanel orderId={order.id} />}
          {refundOptions && <RefundStatus options={refundOptions} />}

          <div className="rounded-lg border-2 border-border-strong bg-card">
            <p className="border-b-2 border-border-strong p-5 font-display text-2xl font-extrabold tracking-tight uppercase">Receipt</p>
            <div className="space-y-3 p-5">
              {orderItems.map((item) => {
                const info = lookup(item.ticketTypeId)
                return (
                  <div key={item.orderItemId} className="flex items-start justify-between gap-3 text-sm">
                    <div className="min-w-0">
                      <p className="truncate font-semibold">
                        {item.quantity} × {info.name}
                      </p>
                      <p className="truncate text-xs text-muted-foreground">{info.event?.title ?? "…"}</p>
                    </div>
                    <span className="shrink-0 font-mono tabular-nums">{formatMoney(item.price, item.currency)}</span>
                  </div>
                )
              })}
              <div className="perforation" />
              <SummaryRow label="Subtotal" value={formatMoney(order.totalPrice, order.currency)} />
              {order.discountAmount > 0 && <SummaryRow label="Promo discount" value={`−${formatMoney(order.discountAmount, order.currency)}`} />}
              {(order.payment?.amountRefunded ?? 0) > 0 && (
                <SummaryRow label="Refunded" value={`−${formatMoney(order.payment?.amountRefunded ?? 0, order.currency)}`} />
              )}
              <SummaryRow label="Total" value={formatMoney(net, order.currency)} strong />
            </div>
          </div>
        </aside>
      </div>
    </div>
  )
}
