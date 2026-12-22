import { useState } from "react"
import { Link } from "react-router"
import { useInfiniteQuery, useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { toast } from "sonner"
import { CircleDollarSign, Download, Eye, FileText, Info, Undo2 } from "lucide-react"

import { EmptyState, ErrorState, LoadingState, PageHeader, StatusBadge } from "@/shared/components/states"
import { Button } from "@/shared/ui/button"
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/shared/ui/dialog"
import { Input } from "@/shared/ui/input"
import { Label } from "@/shared/ui/label"
import { useI18n } from "@/shared/i18n"
import { formatDateTime, formatMoney } from "@/shared/lib/format"
import { errorMessage } from "@/shared/lib/http"
import { cn } from "@/shared/lib/utils"
import { organizationsApi, salesApi } from "../../shared/api"
import { useCurrentOrg, useOrg } from "../../shared/org-context"
import type { CurrencyRevenue, OrganizationOrder, RevenueSummary } from "../../shared/types"
import { lastThirtyDays, WINDOW_DAYS } from "./sales-chart"

function Bars({ days, currency }: { days: CurrencyRevenue["days"]; currency: string }) {
  if (days.length === 0) return <p className="text-sm text-muted-foreground">No sales yet this year.</p>

  const series = lastThirtyDays(days)
  const max = Math.max(1, ...series.map((d) => d.gross))

  return (
    <figure>
      <div className="flex h-40 items-end gap-1" role="img" aria-label={`Daily gross sales, last ${WINDOW_DAYS} days`}>
        {series.map((d) => (
          // Each column is full height so the bar's percentage height has something to resolve against
          // (with an auto-height column every bar collapsed to nothing).
          <div key={d.date} className="group relative flex h-full flex-1 flex-col justify-end">
            {d.gross > 0 ? (
              <div className="w-full rounded-t-sm bg-volt transition-colors group-hover:bg-flare" style={{ height: `${Math.max(3, (d.gross / max) * 100)}%` }} />
            ) : (
              <div className="h-px w-full bg-border" />
            )}
            <span className="pointer-events-none absolute -top-8 left-1/2 z-10 hidden -translate-x-1/2 rounded bg-ink px-2 py-1 font-mono text-[10px] whitespace-nowrap text-paper group-hover:block">
              {d.date}: {formatMoney(d.gross, currency)} · {d.ticketsSold}
            </span>
          </div>
        ))}
      </div>
      <figcaption className="mt-2 flex justify-between font-mono text-[10px] text-muted-foreground">
        <span>{series[0].date}</span>
        <span>{series[series.length - 1].date}</span>
      </figcaption>
    </figure>
  )
}

function FeePlan({ plan }: { plan: RevenueSummary["feePlan"] }) {
  return (
    <p className="flex items-start gap-2 text-xs text-muted-foreground">
      <Info className="mt-0.5 size-3.5 shrink-0" />
      Free until {formatMoney(plan.freeRevenueThresholdPerYear, "USD")} gross a year, then {(plan.rate * 100).toFixed(0)}% + {formatMoney(plan.fixedPerPaidTicket, "USD")} per paid ticket,
      never more than {(plan.capRate * 100).toFixed(0)}% of a ticket. Free tickets never pay a fee; refunds return the fee too.
    </p>
  )
}

function RefundDialog({ order, onDone }: { order: OrganizationOrder; onDone: () => void }) {
  const [open, setOpen] = useState(false)
  const [amount, setAmount] = useState("")
  const value = amount.trim() ? Number(amount) : undefined
  const valid = value === undefined || (value > 0 && value <= order.refundable)

  const refund = useMutation({
    mutationFn: () => salesApi.refund(order.paymentId!, value),
    onSuccess: () => {
      toast.success("Refund sent", { description: "The buyer is notified; a full refund also voids their tickets." })
      setOpen(false)
      onDone()
    },
    onError: (error) => toast.error(errorMessage(error, "Refund failed"))
  })

  return (
    <Dialog open={open} onOpenChange={setOpen}>
      <Button variant="ghost" size="sm" onClick={() => setOpen(true)}>
        <Undo2 /> Refund
      </Button>
      <DialogContent className="sm:max-w-md">
        <DialogHeader>
          <DialogTitle>Refund {order.buyerName}</DialogTitle>
          <DialogDescription>
            Up to {formatMoney(order.refundable, order.currency)}. Leave empty for a full refund (tickets are voided and go back on sale). You’ll confirm with your second factor.
          </DialogDescription>
        </DialogHeader>
        <div className="space-y-1.5">
          <Label htmlFor="refund-amount">Amount ({order.currency})</Label>
          <Input id="refund-amount" type="number" min={0.01} step="0.01" max={order.refundable} placeholder={`Full: ${order.refundable}`} value={amount} onChange={(e) => setAmount(e.target.value)} />
        </div>
        <DialogFooter>
          <Button variant="outline" onClick={() => setOpen(false)}>
            Cancel
          </Button>
          <Button variant="destructive" disabled={!valid || refund.isPending} onClick={() => refund.mutate()}>
            {refund.isPending ? "Refunding…" : value ? `Refund ${formatMoney(value, order.currency)}` : "Refund in full"}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  )
}

/** Addresses are masked; showing one asks for a recent sign-in and is written to the activity log. */
function BuyerEmail({ organizationId, order }: { organizationId: string; order: OrganizationOrder }) {
  const { t } = useI18n()
  const reveal = useMutation({
    mutationFn: () => salesApi.revealBuyerEmail(organizationId, order.orderId),
    onError: (error) => toast.error(errorMessage(error))
  })

  return (
    <p className="flex items-center gap-1 font-mono text-[11px] text-muted-foreground">
      <span className="break-all">{reveal.data?.email ?? order.buyerEmail}</span>
      {!reveal.data && order.buyerEmail && (
        <Button
          variant="ghost"
          size="icon-sm"
          title={t("studio.sales.showEmailHint")}
          aria-label={t("studio.sales.showEmail", { name: order.buyerName })}
          disabled={reveal.isPending}
          onClick={() => reveal.mutate()}
        >
          <Eye />
        </Button>
      )}
    </p>
  )
}

function Orders() {
  const org = useCurrentOrg()
  const { can } = useOrg()
  const queryClient = useQueryClient()
  const [eventId, setEventId] = useState("")
  const events = useQuery({ queryKey: ["org-events", org.id], queryFn: ({ signal }) => organizationsApi.events(org.id, signal) })
  const orders = useInfiniteQuery({
    queryKey: ["org-orders", org.id, eventId],
    queryFn: ({ pageParam, signal }) => salesApi.orders(org.id, { eventId: eventId || undefined, cursor: pageParam }, signal),
    initialPageParam: null as string | null,
    getNextPageParam: (last) => last.nextCursor
  })
  const rows = orders.data?.pages.flatMap((p) => p.items) ?? []
  const refresh = () => {
    void queryClient.invalidateQueries({ queryKey: ["org-orders", org.id] })
    void queryClient.invalidateQueries({ queryKey: ["revenue", org.id] })
  }

  return (
    <section className="mt-12">
      <div className="mb-4 flex flex-wrap items-end justify-between gap-3">
        <h2 className="text-display text-3xl uppercase">Orders</h2>
        <select aria-label="Filter by event" value={eventId} onChange={(e) => setEventId(e.target.value)} className="h-10 rounded-md border-2 border-input bg-background px-3 text-sm">
          <option value="">All events</option>
          {events.data?.map((e) => (
            <option key={e.id} value={e.id}>
              {e.title}
            </option>
          ))}
        </select>
      </div>
      {orders.isPending ? (
        <LoadingState />
      ) : orders.isError ? (
        <ErrorState error={orders.error} onRetry={() => void orders.refetch()} />
      ) : rows.length === 0 ? (
        <EmptyState title="No orders yet" description="They show up here the moment a fan checks out." />
      ) : (
        <div className="overflow-x-auto rounded-lg border-2 border-border-strong">
          <table className="w-full min-w-[46rem] text-sm">
            <thead className="bg-muted text-left font-mono text-[11px] tracking-wider uppercase">
              <tr>
                <th className="px-4 py-3">Buyer</th>
                <th className="px-4 py-3">When</th>
                <th className="px-4 py-3">Status</th>
                <th className="px-4 py-3 text-right">Tickets</th>
                <th className="px-4 py-3 text-right">Paid</th>
                <th className="px-4 py-3 text-right">Fee</th>
                <th className="sticky right-0 bg-muted px-4 py-3 md:static" />
              </tr>
            </thead>
            <tbody className="divide-y-2 divide-border bg-card">
              {rows.map((o) => (
                <tr key={o.orderId}>
                  <td className="px-4 py-3">
                    <p className="font-semibold">{o.buyerName}</p>
                    <BuyerEmail organizationId={org.id} order={o} />
                  </td>
                  <td className="px-4 py-3 whitespace-nowrap">{formatDateTime(o.createdAtUtc)}</td>
                  <td className="px-4 py-3">
                    <StatusBadge status={o.paymentStatus === "PartiallyRefunded" ? "Partially refunded" : o.status} />
                  </td>
                  <td className="px-4 py-3 text-right tabular-nums">{o.tickets}</td>
                  <td className="px-4 py-3 text-right font-mono tabular-nums">{formatMoney(o.total - o.discount, o.currency)}</td>
                  <td className="px-4 py-3 text-right font-mono text-muted-foreground tabular-nums">{formatMoney(o.platformFee, o.currency)}</td>
                  <td className="sticky right-0 bg-card shadow-[-8px_0_8px_-8px_rgba(0,0,0,0.5)] md:static md:shadow-none px-4 py-3 text-right">{can("ManageFinance") && o.paymentId && o.refundable > 0 && <RefundDialog order={o} onDone={refresh} />}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
      {orders.hasNextPage && (
        <div className="mt-4 text-center">
          <Button variant="outline" disabled={orders.isFetchingNextPage} onClick={() => void orders.fetchNextPage()}>
            {orders.isFetchingNextPage ? "Loading…" : "Older orders"}
          </Button>
        </div>
      )}
    </section>
  )
}

/** Documents for the seller's bookkeeping: the printable annual statement and the ledger as CSV. */
function Statements({ year }: { year: number }) {
  const org = useCurrentOrg()
  const [month, setMonth] = useState(0)
  const exportCsv = useMutation({
    mutationFn: () => salesApi.downloadLedger(org.id, year, month || undefined),
    onError: (error) => toast.error(errorMessage(error))
  })

  return (
    <section className="mt-8 rounded-lg border-2 border-border-strong bg-card p-5" aria-labelledby="statements-heading">
      <div className="flex flex-wrap items-start justify-between gap-4">
        <div className="min-w-0 max-w-xl">
          <h2 id="statements-heading" className="text-display text-2xl uppercase">
            Statements &amp; exports
          </h2>
          <p className="mt-1 text-sm text-muted-foreground">
            You are the seller of your tickets. Hand these to your accountant: the annual statement summarises each month, the CSV lists every sale and
            refund line with Evently's fee.
          </p>
        </div>
        <div className="flex flex-wrap items-center gap-2">
          <Button asChild variant="volt" size="sm">
            <Link to={`/statements/${year}`}>
              <FileText /> {year} statement
            </Link>
          </Button>
          <select aria-label="Export period" value={month} onChange={(e) => setMonth(Number(e.target.value))} className="h-9 rounded-md border-2 border-input bg-background px-2 text-sm">
            <option value={0}>Whole {year}</option>
            {Array.from({ length: 12 }, (_, i) => (
              <option key={i + 1} value={i + 1}>
                {new Date(Date.UTC(year, i, 1)).toLocaleString(undefined, { month: "long", timeZone: "UTC" })}
              </option>
            ))}
          </select>
          <Button variant="outline" size="sm" onClick={() => exportCsv.mutate()} disabled={exportCsv.isPending}>
            <Download /> {exportCsv.isPending ? "Preparing…" : "Ledger CSV"}
          </Button>
        </div>
      </div>
    </section>
  )
}

/** Detailed revenue: gross, Evently's fee, what you keep — per currency, event and day. */
export function SalesPage() {
  const org = useCurrentOrg()
  const thisYear = new Date().getFullYear()
  const [year, setYear] = useState(thisYear)
  const revenue = useQuery({ queryKey: ["revenue", org.id, year], queryFn: ({ signal }) => salesApi.revenue(org.id, year, signal) })
  const [currencyIndex, setCurrencyIndex] = useState(0)
  const current = revenue.data?.currencies[currencyIndex] ?? revenue.data?.currencies[0]

  return (
    <div>
      <PageHeader
        eyebrow={org.name}
        title="Sales & payouts"
        description="Every paid order is booked on your ledger with Evently’s fee beside it. Refunds book negative lines and return the fee pro rata."
        actions={
          <select aria-label="Year" value={year} onChange={(e) => setYear(Number(e.target.value))} className="h-10 rounded-md border-2 border-input bg-background px-3 text-sm">
            {[thisYear, thisYear - 1, thisYear - 2].map((y) => (
              <option key={y} value={y}>
                {y}
              </option>
            ))}
          </select>
        }
      />

      {revenue.isPending ? (
        <LoadingState rows={3} />
      ) : revenue.isError ? (
        <ErrorState error={revenue.error} onRetry={() => void revenue.refetch()} />
      ) : !current ? (
        <>
          <EmptyState icon={<CircleDollarSign className="size-5" />} title={`No sales in ${year}`} description="Publish an event and share the link — revenue lands here in real time." />
          <div className="mt-4">
            <FeePlan plan={revenue.data.feePlan} />
          </div>
        </>
      ) : (
        <>
          {revenue.data.currencies.length > 1 && (
            <div className="mb-4 flex gap-2">
              {revenue.data.currencies.map((c, i) => (
                <button key={c.currency} type="button" onClick={() => setCurrencyIndex(i)} className={cn("rounded-full border-2 px-3 py-1 font-mono text-xs font-bold", i === currencyIndex ? "border-border-strong bg-foreground text-background" : "border-border")}>
                  {c.currency}
                </button>
              ))}
            </div>
          )}
          <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3 2xl:grid-cols-5">
            {[
              ["Gross", formatMoney(current.gross, current.currency)],
              ["Evently fee", formatMoney(current.fees, current.currency)],
              ["You keep", formatMoney(current.net, current.currency)],
              ["Refunded", formatMoney(current.refunded, current.currency)],
              ["Tickets", String(current.ticketsSold)]
            ].map(([label, value], i) => (
              <div key={label} className={cn("rounded-lg border-2 border-border-strong p-5", i === 2 ? "bg-volt text-volt-ink" : "bg-card")}>
                <p className={cn("label-micro", i === 2 && "text-volt-ink/70")}>{label}</p>
                <p className="mt-2 font-display text-2xl font-extrabold tracking-tight whitespace-nowrap tabular-nums sm:text-3xl">{value}</p>
              </div>
            ))}
          </div>

          <div className="mt-6 grid gap-6 lg:grid-cols-[minmax(0,1.4fr)_minmax(0,1fr)]">
            <div className="rounded-lg border-2 border-border-strong bg-card p-5">
              <p className="label-micro mb-4">Daily gross</p>
              <Bars days={current.days} currency={current.currency} />
            </div>
            <div className="space-y-4 rounded-lg border-2 border-border-strong bg-card p-5">
              <p className="label-micro">Free allowance</p>
              <div>
                <div className="h-3 overflow-hidden rounded-full border-2 border-border-strong">
                  <div
                    className="h-full bg-sky"
                    style={{ width: `${Math.min(100, (current.gross / revenue.data.feePlan.freeRevenueThresholdPerYear) * 100)}%` }}
                  />
                </div>
                <p className="mt-2 text-sm">
                  {current.freeAllowanceRemaining > 0 ? (
                    <>
                      <strong>{formatMoney(current.freeAllowanceRemaining, current.currency)}</strong> left before fees start.
                    </>
                  ) : (
                    "Threshold reached — fees apply to sales above it."
                  )}
                </p>
              </div>
              <FeePlan plan={revenue.data.feePlan} />
            </div>
          </div>

          <section className="mt-8">
            <h2 className="text-display mb-4 text-3xl uppercase">By event</h2>
            <div className="overflow-x-auto rounded-lg border-2 border-border-strong">
              <table className="w-full min-w-[36rem] text-sm">
                <thead className="bg-muted text-left font-mono text-[11px] tracking-wider uppercase">
                  <tr>
                    <th className="px-4 py-3">Event</th>
                    <th className="px-4 py-3 text-right">Tickets</th>
                    <th className="px-4 py-3 text-right">Gross</th>
                    <th className="px-4 py-3 text-right">Fee</th>
                    <th className="px-4 py-3 text-right">Net</th>
                  </tr>
                </thead>
                <tbody className="divide-y-2 divide-border bg-card">
                  {current.events.map((e) => (
                    <tr key={e.eventId}>
                      <td className="px-4 py-3 font-semibold">{e.title}</td>
                      <td className="px-4 py-3 text-right tabular-nums">{e.ticketsSold}</td>
                      <td className="px-4 py-3 text-right font-mono tabular-nums">{formatMoney(e.gross, current.currency)}</td>
                      <td className="px-4 py-3 text-right font-mono text-muted-foreground tabular-nums">{formatMoney(e.fees, current.currency)}</td>
                      <td className="px-4 py-3 text-right font-mono font-bold tabular-nums">{formatMoney(e.net, current.currency)}</td>
                    </tr>
                  ))}
                </tbody>
              </table>
            </div>
          </section>
        </>
      )}

      <Statements year={year} />

      <Orders />
    </div>
  )
}
