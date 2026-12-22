import { Link, useParams } from "react-router"
import { useMutation, useQuery } from "@tanstack/react-query"
import { toast } from "sonner"
import { ArrowLeft, Download, Printer } from "lucide-react"

import { ErrorState, LoadingState } from "@/shared/components/states"
import { Button } from "@/shared/ui/button"
import { countryName } from "@/shared/lib/countries"
import { formatDateTime, formatMoney } from "@/shared/lib/format"
import { errorMessage } from "@/shared/lib/http"
import { salesApi } from "../../shared/api"
import { useCurrentOrg } from "../../shared/org-context"
import type { LegalParty } from "../../shared/types"

const MONTHS = ["January", "February", "March", "April", "May", "June", "July", "August", "September", "October", "November", "December"]

function Party({ label, party }: { label: string; party: LegalParty | null }) {
  return (
    <div className="min-w-0">
      <p className="label-micro mb-1">{label}</p>
      {party ? (
        <address className="text-sm not-italic">
          <strong className="block">{party.legalName}</strong>
          {party.tradingName && party.tradingName !== party.legalName && <span className="block text-muted-foreground">trading as {party.tradingName}</span>}
          <span className="block whitespace-pre-line">{party.address}</span>
          <span className="block">{countryName(party.countryCode)}</span>
          {party.taxId && <span className="block font-mono text-xs">Tax ID {party.taxId}</span>}
          <span className="block text-muted-foreground">{party.email}</span>
        </address>
      ) : (
        <p className="text-sm text-destructive">Seller details missing — complete Legal &amp; tax.</p>
      )}
    </div>
  )
}

/**
 * Annual statement for the seller's records and accountant: monthly sales, refunds, Evently's fee and net, per
 * currency, from the append-only ledger. Printable (browser "Save as PDF") and backed by the ledger CSV.
 */
export function StatementPage() {
  const org = useCurrentOrg()
  const year = Number(useParams().year) || new Date().getFullYear()

  const statement = useQuery({ queryKey: ["statement", org.id, year], queryFn: ({ signal }) => salesApi.statement(org.id, year, signal) })
  const exportCsv = useMutation({
    mutationFn: () => salesApi.downloadLedger(org.id, year),
    onError: (error) => toast.error(errorMessage(error))
  })

  if (statement.isPending) return <LoadingState rows={4} />
  if (statement.isError) return <ErrorState error={statement.error} onRetry={() => void statement.refetch()} />

  const data = statement.data

  return (
    <article className="mx-auto max-w-4xl print:max-w-none print:text-black">
      <div className="mb-6 flex flex-wrap items-center justify-between gap-3 print:hidden">
        <Button asChild variant="ghost" size="sm">
          <Link to="/sales">
            <ArrowLeft /> Sales &amp; payouts
          </Link>
        </Button>
        <div className="flex flex-wrap gap-2">
          <Button variant="outline" size="sm" onClick={() => exportCsv.mutate()} disabled={exportCsv.isPending}>
            <Download /> Ledger CSV
          </Button>
          <Button variant="volt" size="sm" onClick={() => window.print()}>
            <Printer /> Print / save PDF
          </Button>
        </div>
      </div>

      <header className="mb-8 border-b-2 border-border-strong pb-6">
        <p className="label-micro">Seller statement</p>
        <h1 className="font-display text-4xl font-extrabold tracking-tight">Year {data.year}</h1>
        <p className="mt-1 text-sm text-muted-foreground">Generated {formatDateTime(data.generatedAtUtc)} · months cut in {data.timeZone.replaceAll("_", " ")}</p>
        <div className="mt-6 grid gap-6 sm:grid-cols-2">
          <Party label="Seller of record" party={data.seller} />
          <Party label="Marketplace (collects payment for the seller)" party={data.marketplace} />
        </div>
      </header>

      {data.currencies.length === 0 ? (
        <p className="rounded-lg border-2 border-dashed p-8 text-center text-muted-foreground">No sales were booked in {data.year}.</p>
      ) : (
        data.currencies.map((c) => (
          <section key={c.currency} className="mb-10 break-inside-avoid">
            <h2 className="mb-3 font-display text-2xl font-extrabold">{c.currency}</h2>
            <div className="overflow-x-auto rounded-lg border-2 border-border-strong">
              <table className="w-full min-w-[40rem] text-sm">
                <thead className="bg-muted text-left font-mono text-[11px] tracking-wider uppercase">
                  <tr>
                    <th className="px-3 py-2">Month</th>
                    <th className="px-3 py-2 text-right">Orders</th>
                    <th className="px-3 py-2 text-right">Tickets</th>
                    <th className="px-3 py-2 text-right">Sales</th>
                    <th className="px-3 py-2 text-right">Refunds</th>
                    <th className="px-3 py-2 text-right">Evently fee</th>
                    <th className="px-3 py-2 text-right">You keep</th>
                  </tr>
                </thead>
                <tbody className="divide-y divide-border bg-card tabular-nums">
                  {c.months.map((m) => (
                    <tr key={m.month}>
                      <td className="px-3 py-2">{MONTHS[m.month - 1]}</td>
                      <td className="px-3 py-2 text-right">{m.orders}</td>
                      <td className="px-3 py-2 text-right">{m.tickets}</td>
                      <td className="px-3 py-2 text-right font-mono">{formatMoney(m.sales, c.currency)}</td>
                      <td className="px-3 py-2 text-right font-mono">{m.refunds ? `−${formatMoney(m.refunds, c.currency)}` : "—"}</td>
                      <td className="px-3 py-2 text-right font-mono">{formatMoney(m.fees, c.currency)}</td>
                      <td className="px-3 py-2 text-right font-mono font-bold">{formatMoney(m.net, c.currency)}</td>
                    </tr>
                  ))}
                </tbody>
                <tfoot className="border-t-2 border-border-strong bg-muted font-bold tabular-nums">
                  <tr>
                    <td className="px-3 py-2">Total</td>
                    <td className="px-3 py-2 text-right">{c.totals.orders}</td>
                    <td className="px-3 py-2 text-right">{c.totals.tickets}</td>
                    <td className="px-3 py-2 text-right font-mono">{formatMoney(c.totals.sales, c.currency)}</td>
                    <td className="px-3 py-2 text-right font-mono">{c.totals.refunds ? `−${formatMoney(c.totals.refunds, c.currency)}` : "—"}</td>
                    <td className="px-3 py-2 text-right font-mono">{formatMoney(c.totals.fees, c.currency)}</td>
                    <td className="px-3 py-2 text-right font-mono">{formatMoney(c.totals.net, c.currency)}</td>
                  </tr>
                </tfoot>
              </table>
            </div>
          </section>
        ))
      )}

      <footer className="space-y-2 border-t-2 border-border-strong pt-6 text-xs text-muted-foreground">
        <p>
          The seller of record sold these tickets to fans; Evently acted as the marketplace and collected the payments on the seller's behalf. Sales are
          ticket prices paid by fans after discounts; refunds are returned to fans; the Evently fee is invoiced to the seller separately.
        </p>
        <p>
          This statement summarises Evently's records for the seller's own bookkeeping and tax filing. It is not a tax invoice and does not replace any
          invoice or declaration the seller must issue under its local law. Line-by-line detail: Ledger CSV.
        </p>
      </footer>
    </article>
  )
}
