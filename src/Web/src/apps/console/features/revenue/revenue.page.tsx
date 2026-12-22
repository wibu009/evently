import { useState } from "react"
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { toast } from "sonner"
import { AlertTriangle, CheckCircle2 } from "lucide-react"

import { EmptyState, ErrorState, LoadingState, PageHeader } from "@/shared/components/states"
import { useI18n } from "@/shared/i18n"
import { Button } from "@/shared/ui/button"
import { Input } from "@/shared/ui/input"
import { countryName } from "@/shared/lib/countries"
import { formatDateTime, formatMoney } from "@/shared/lib/format"
import { errorMessage } from "@/shared/lib/http"
import { consoleApi } from "../../api"
import { ExportButton, RevealButton } from "../../shared/personal-data"

/**
 * One month of Evently's fees per seller, with the seller's legal details: the basis for Evently's own invoices
 * (e-invoices) for its platform fee. The CSV carries the same rows for the accounting / e-invoice tool.
 */
function FeeStatement({ year }: { year: number }) {
  const { t } = useI18n()
  const now = new Date()
  const [month, setMonth] = useState(year === now.getFullYear() ? now.getMonth() + 1 : 12)
  const statement = useQuery({ queryKey: ["fee-statement", year, month], queryFn: ({ signal }) => consoleApi.feeStatement(year, month, signal) })
  const missingSellers = statement.data?.lines.filter((l) => !l.seller).length ?? 0

  return (
    <section className="mt-12" aria-labelledby="fee-statement-heading">
      <div className="mb-4 flex flex-wrap items-end justify-between gap-3">
        <div className="min-w-0 max-w-2xl">
          <h2 id="fee-statement-heading" className="text-display text-3xl uppercase">
            Fee statement
          </h2>
          <p className="mt-1 text-sm text-muted-foreground">
            What Evently invoices each seller for the month. Sellers sold the tickets; Evently&apos;s own revenue is the fee only.
          </p>
        </div>
        <div className="flex flex-wrap items-center gap-2">
          <select aria-label="Month" value={month} onChange={(e) => setMonth(Number(e.target.value))} className="h-10 rounded-md border-2 border-input bg-background px-3 text-sm">
            {Array.from({ length: 12 }, (_, i) => (
              <option key={i + 1} value={i + 1}>
                {new Date(Date.UTC(year, i, 1)).toLocaleString(undefined, { month: "long", timeZone: "UTC" })} {year}
              </option>
            ))}
          </select>
          <ExportButton
            label={t("console.access.feeStatementCsv")}
            target={{ scope: "fee-statement", parameters: { year: String(year), month: String(month) } }}
            download={(reason) => consoleApi.downloadFeeStatement(year, month, reason)}
          />
        </div>
      </div>

      {missingSellers > 0 && (
        <p className="mb-4 flex items-start gap-2 rounded-md border-2 border-flare/60 bg-flare/10 p-3 text-sm">
          <AlertTriangle className="mt-0.5 size-4 shrink-0 text-flare" />
          {missingSellers} seller{missingSellers === 1 ? " has" : "s have"} no legal details on file, so their fee invoices can&apos;t be issued yet.
        </p>
      )}

      {statement.isPending ? (
        <LoadingState />
      ) : statement.isError ? (
        <ErrorState error={statement.error} onRetry={() => void statement.refetch()} />
      ) : statement.data.lines.length === 0 ? (
        <EmptyState title="No fees this month" />
      ) : (
        <>
          <ul className="space-y-3 md:hidden">
            {statement.data.lines.map((l) => (
              <li key={`${l.organizationId}-${l.currency}`} className="rounded-lg border-2 border-border-strong bg-card p-4">
                <p className="font-semibold [overflow-wrap:anywhere]">{l.seller?.legalName ?? "Seller details missing"}</p>
                <p className="text-xs text-muted-foreground">
                  {l.seller ? [l.seller.tradingName, countryName(l.seller.countryCode), l.seller.taxId].filter(Boolean).join(" · ") : l.organizationId}
                </p>
                <p className="mt-2 font-mono text-lg font-bold">{formatMoney(l.netFees, l.currency)}</p>
                <p className="text-xs text-muted-foreground">
                  on {formatMoney(l.gross, l.currency)} · {l.orders} orders{l.feeRefunds ? ` · fee refunds ${formatMoney(l.feeRefunds, l.currency)}` : ""}
                </p>
              </li>
            ))}
          </ul>
          <div className="hidden overflow-x-auto rounded-lg border-2 border-border-strong md:block">
            <table className="w-full text-sm">
              <thead className="bg-muted text-left font-mono text-[11px] tracking-wider uppercase">
                <tr>
                  <th className="px-4 py-3">Seller (legal)</th>
                  <th className="px-4 py-3">Country · tax ID</th>
                  <th className="px-4 py-3 text-right">Orders</th>
                  <th className="px-4 py-3 text-right">Gross</th>
                  <th className="px-4 py-3 text-right">Fee refunds</th>
                  <th className="px-4 py-3 text-right whitespace-nowrap">Fees to invoice</th>
                </tr>
              </thead>
              <tbody className="divide-y-2 divide-border bg-card">
                {statement.data.lines.map((l) => (
                  <tr key={`${l.organizationId}-${l.currency}`}>
                    <td className="px-4 py-3">
                      <p className="font-semibold">{l.seller?.legalName ?? <span className="text-destructive">Missing</span>}</p>
                      <p className="text-xs text-muted-foreground">{l.seller?.tradingName}</p>
                    </td>
                    <td className="px-4 py-3 text-xs">
                      {l.seller ? countryName(l.seller.countryCode) : "—"}
                      {l.seller?.taxId && <span className="block font-mono">{l.seller.taxId}</span>}
                      {l.seller && (
                        <RevealButton key={`${year}-${month}`} reveal={(reason) => consoleApi.revealSeller(year, month, l.organizationId, reason)}>
                          {(seller) => (
                            <span className="mt-1 block rounded-md bg-muted p-2 [overflow-wrap:anywhere]">
                              {[seller.taxId, seller.address, seller.email].filter(Boolean).join(" · ")}
                            </span>
                          )}
                        </RevealButton>
                      )}
                    </td>
                    <td className="px-4 py-3 text-right tabular-nums">{l.orders}</td>
                    <td className="px-4 py-3 text-right font-mono tabular-nums">{formatMoney(l.gross, l.currency)}</td>
                    <td className="px-4 py-3 text-right font-mono tabular-nums">{l.feeRefunds ? formatMoney(l.feeRefunds, l.currency) : "—"}</td>
                    <td className="px-4 py-3 text-right font-mono font-bold tabular-nums">{formatMoney(l.netFees, l.currency)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <p className="mt-3 text-xs text-muted-foreground">
            Month in {statement.data.timeZone.replaceAll("_", " ")} · Issuer: {statement.data.issuer.legalName || "not configured (Ticketing:Platform)"}
            {statement.data.issuer.taxId ? ` · ${statement.data.issuer.taxId}` : ""}
          </p>
        </>
      )}
    </section>
  )
}

/** What Evently earned: platform fees per organization and currency. */
export function RevenuePage() {
  const thisYear = new Date().getFullYear()
  const [year, setYear] = useState(thisYear)
  const revenue = useQuery({ queryKey: ["console-revenue", year], queryFn: ({ signal }) => consoleApi.revenue(year, signal) })
  const orgs = useQuery({ queryKey: ["console-orgs", "", ""], queryFn: ({ signal }) => consoleApi.organizations({}, signal) })
  const nameOf = new Map(orgs.data?.map((o) => [o.id, o.name]))

  const totals = new Map<string, { gross: number; fees: number }>()
  for (const row of revenue.data ?? []) {
    const t = totals.get(row.currency) ?? { gross: 0, fees: 0 }
    totals.set(row.currency, { gross: t.gross + row.gross, fees: t.fees + row.fees })
  }

  return (
    <div>
      <PageHeader
        eyebrow="Finance"
        title={useI18n().t("console.revenueTitle")}
        description="Fees booked on organizers’ ledgers. Refunds return fees pro rata, so these are net figures."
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
        <LoadingState />
      ) : revenue.isError ? (
        <ErrorState error={revenue.error} onRetry={() => void revenue.refetch()} />
      ) : revenue.data.length === 0 ? (
        <EmptyState title={`No sales in ${year}`} />
      ) : (
        <>
          <div className="mb-8 grid gap-4 sm:grid-cols-2 lg:grid-cols-4">
            {[...totals].map(([currency, t]) => (
              <div key={currency} className="rounded-lg border-2 border-border-strong bg-card p-5">
                <p className="label-micro">Fees · {currency}</p>
                <p className="mt-2 font-display text-3xl font-extrabold tabular-nums">{formatMoney(t.fees, currency)}</p>
                <p className="text-xs text-muted-foreground">on {formatMoney(t.gross, currency)} gross</p>
              </div>
            ))}
          </div>
          <div className="overflow-x-auto rounded-lg border-2 border-border-strong">
            <table className="w-full min-w-[40rem] text-sm">
              <thead className="bg-muted text-left font-mono text-[11px] tracking-wider uppercase">
                <tr>
                  <th className="px-4 py-3">Organization</th>
                  <th className="px-4 py-3 text-right">Orders</th>
                  <th className="px-4 py-3 text-right">Tickets</th>
                  <th className="px-4 py-3 text-right">Gross</th>
                  <th className="px-4 py-3 text-right">Fees</th>
                  <th className="px-4 py-3 text-right">Take rate</th>
                </tr>
              </thead>
              <tbody className="divide-y-2 divide-border bg-card">
                {revenue.data.map((r) => (
                  <tr key={`${r.organizationId}-${r.currency}`}>
                    <td className="px-4 py-3 font-semibold">{nameOf.get(r.organizationId) ?? r.organizationId}</td>
                    <td className="px-4 py-3 text-right tabular-nums">{r.orders}</td>
                    <td className="px-4 py-3 text-right tabular-nums">{r.ticketsSold}</td>
                    <td className="px-4 py-3 text-right font-mono tabular-nums">{formatMoney(r.gross, r.currency)}</td>
                    <td className="px-4 py-3 text-right font-mono font-bold tabular-nums">{formatMoney(r.fees, r.currency)}</td>
                    <td className="px-4 py-3 text-right font-mono tabular-nums">{r.gross > 0 ? `${((r.fees / r.gross) * 100).toFixed(2)}%` : "—"}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </>
      )}

      <FeeStatement year={year} />
      <SellerFeeAccounts />
    </div>
  )
}

function SellerFeeAccounts() {
  const queryClient = useQueryClient()
  const accounts = useQuery({ queryKey: ["console-fee-accounts"], queryFn: ({ signal }) => consoleApi.feeAccounts(false, signal) })
  const [settlingKey, setSettlingKey] = useState<string | null>(null)
  const [refText, setRefText] = useState("")
  const [creditKey, setCreditKey] = useState<string | null>(null)
  const [creditAmount, setCreditAmount] = useState("")

  const settle = useMutation({
    mutationFn: (vars: { orgId: string; currency: string; amount: number; reference: string }) =>
      consoleApi.recordFeeSettlement(vars.orgId, { currency: vars.currency, amount: vars.amount, reference: vars.reference }),
    onSuccess: () => {
      toast.success("Fee settlement recorded")
      setSettlingKey(null)
      setRefText("")
      void queryClient.invalidateQueries({ queryKey: ["console-fee-accounts"] })
    },
    onError: (error) => toast.error(errorMessage(error))
  })

  const addCredits = useMutation({
    mutationFn: (vars: { orgId: string; currency: string; amount: number; reference: string }) =>
      consoleApi.addFeeCredits(vars.orgId, { currency: vars.currency, amount: vars.amount, reference: vars.reference }),
    onSuccess: () => {
      toast.success("Fee credits recorded")
      setCreditKey(null)
      setCreditAmount("")
      setRefText("")
      void queryClient.invalidateQueries({ queryKey: ["console-fee-accounts"] })
    },
    onError: (error) => toast.error(errorMessage(error))
  })

  return (
    <section className="mt-12" aria-labelledby="fee-accounts-heading">
      <h2 id="fee-accounts-heading" className="text-display mb-2 text-3xl uppercase">
        Seller fee accounts (BYOPG)
      </h2>
      <p className="mb-4 text-sm text-muted-foreground">
        Accrued platform fees for organizers running direct gateways. Record invoice payments to clear balances, and prepaid credits once the seller's payment has arrived.
      </p>
      {accounts.isPending ? (
        <LoadingState />
      ) : accounts.isError ? (
        <ErrorState error={accounts.error} onRetry={() => void accounts.refetch()} />
      ) : accounts.data.length === 0 ? (
        <EmptyState title="No BYOPG fee balances yet" />
      ) : (
        <div className="overflow-x-auto rounded-lg border-2 border-border-strong">
          <table className="w-full min-w-[44rem] text-sm">
            <thead className="bg-muted text-left font-mono text-[11px] tracking-wider uppercase">
              <tr>
                <th className="px-4 py-3">Organization</th>
                <th className="px-4 py-3">Mode</th>
                <th className="px-4 py-3 text-right">Credits</th>
                <th className="px-4 py-3 text-right">Unpaid fees</th>
                <th className="px-4 py-3">Status</th>
                <th className="px-4 py-3 text-right">Settlement</th>
              </tr>
            </thead>
            <tbody className="divide-y-2 divide-border bg-card">
              {accounts.data.map((a) => {
                const key = `${a.organizationId}-${a.currency}`
                return (
                  <tr key={key}>
                    <td className="px-4 py-3 font-semibold">{a.organizationName ?? a.organizationId}</td>
                    <td className="px-4 py-3 font-mono text-xs">{a.billingMode}</td>
                    <td className="px-4 py-3 text-right font-mono tabular-nums">{formatMoney(a.creditBalance, a.currency)}</td>
                    <td className="px-4 py-3 text-right font-mono font-bold tabular-nums">{formatMoney(a.unpaidFeeBalance, a.currency)}</td>
                    <td className="px-4 py-3 text-xs">
                      {a.billingBlocked ? (
                        <span className="rounded-full bg-destructive px-2 py-0.5 font-mono text-[10px] font-bold text-destructive-foreground uppercase">Blocked</span>
                      ) : (
                        <span className="inline-flex items-center gap-1 font-mono text-[10px] font-bold text-success uppercase">
                          <CheckCircle2 className="size-3" /> Active
                        </span>
                      )}
                      {a.gracePeriodEndsAtUtc && a.unpaidFeeBalance > 0 && (
                        <span className="mt-1 block text-[11px] text-muted-foreground">Grace until {formatDateTime(a.gracePeriodEndsAtUtc)}</span>
                      )}
                    </td>
                    <td className="px-4 py-3 text-right">
                      {a.unpaidFeeBalance === 0 &&
                        (creditKey === key ? (
                          <div className="flex items-center justify-end gap-2">
                            <Input
                              type="number"
                              min="0.01"
                              step="0.01"
                              value={creditAmount}
                              onChange={(e) => setCreditAmount(e.target.value)}
                              placeholder="Amount"
                              aria-label="Credit amount"
                              className="h-8 w-24 font-mono text-xs"
                            />
                            <Input
                              value={refText}
                              onChange={(e) => setRefText(e.target.value)}
                              placeholder="Payment ref"
                              aria-label="Payment reference"
                              className="h-8 w-36 font-mono text-xs"
                            />
                            <Button
                              size="sm"
                              variant="volt"
                              disabled={addCredits.isPending || !refText.trim() || !(Number(creditAmount) > 0)}
                              onClick={() =>
                                addCredits.mutate({ orgId: a.organizationId, currency: a.currency, amount: Number(creditAmount), reference: refText.trim() })
                              }
                            >
                              Save
                            </Button>
                          </div>
                        ) : (
                          <Button size="sm" variant="outline" onClick={() => setCreditKey(key)}>
                            Add credits
                          </Button>
                        ))}
                      {a.unpaidFeeBalance > 0 &&
                        (settlingKey === key ? (
                          <div className="flex items-center justify-end gap-2">
                            <Input
                              value={refText}
                              onChange={(e) => setRefText(e.target.value)}
                              placeholder="Invoice / wire ref"
                              className="h-8 w-40 font-mono text-xs"
                            />
                            <Button
                              size="sm"
                              variant="volt"
                              disabled={settle.isPending || !refText.trim()}
                              onClick={() => settle.mutate({ orgId: a.organizationId, currency: a.currency, amount: a.unpaidFeeBalance, reference: refText.trim() })}
                            >
                              Save
                            </Button>
                          </div>
                        ) : (
                          <Button size="sm" variant="outline" onClick={() => setSettlingKey(key)}>
                            Mark paid
                          </Button>
                        ))}
                    </td>
                  </tr>
                )
              })}
            </tbody>
          </table>
        </div>
      )}
    </section>
  )
}
