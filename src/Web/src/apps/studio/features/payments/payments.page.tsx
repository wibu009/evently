import { useQuery } from "@tanstack/react-query"
import { CheckCircle2 } from "lucide-react"

import { EmptyState, ErrorState, LoadingState, PageHeader } from "@/shared/components/states"
import { formatDateTime, formatMoney } from "@/shared/lib/format"
import { feeAccountApi, organizationsApi } from "../../shared/api"
import { useCurrentOrg, useOrg } from "../../shared/org-context"
import { PaymentGateways } from "./payment-gateways"

export function PaymentsPage() {
  const org = useCurrentOrg()
  const { can } = useOrg()
  const canManageConnections = can("ManageMembers")
  const canManageFinance = can("ManageFinance")

  const sellerQuery = useQuery({ queryKey: ["seller-profile", org.id], queryFn: ({ signal }) => organizationsApi.seller(org.id, signal) })
  const feeAccountQuery = useQuery({
    queryKey: ["fee-account", org.id],
    queryFn: ({ signal }) => feeAccountApi.overview(org.id, signal)
  })

  return (
    <div className="space-y-12">
      <PageHeader
        eyebrow="Get paid"
        title="Payments"
        description="Ticket money goes straight to your own account — Evently never holds it."
      />

      <section aria-label="Payment gateways">
        <PaymentGateways orgId={org.id} sellerCountry={sellerQuery.data?.seller?.countryCode} canManage={canManageConnections} />
      </section>

      <section aria-labelledby="fee-account-heading" className="border-t-2 border-border-strong pt-8">
        <div className="mb-4">
          <h2 id="fee-account-heading" className="text-display text-2xl uppercase">
            Platform fee account
          </h2>
          <p className="mt-1 text-sm text-muted-foreground">
            With Stripe, Evently’s fee is taken automatically at each payment. With PayOS, fees above the yearly free allowance are tracked here and invoiced.
          </p>
        </div>

        {feeAccountQuery.isPending ? (
          <LoadingState rows={2} />
        ) : feeAccountQuery.isError ? (
          <ErrorState error={feeAccountQuery.error} onRetry={() => void feeAccountQuery.refetch()} />
        ) : (
          <div className="grid gap-6 lg:grid-cols-[minmax(0,1fr)_22rem]">
            <div className="space-y-4">
              {feeAccountQuery.data.accounts.length === 0 ? (
                <EmptyState title="No platform fees accrued yet" description="Sales within the annual free allowance carry zero fees." />
              ) : (
                <div className="grid gap-4 sm:grid-cols-2">
                  {feeAccountQuery.data.accounts.map((acc) => (
                    <div key={acc.id} className="rounded-lg border-2 border-border-strong bg-card p-5">
                      <div className="flex items-center justify-between">
                        <span className="font-mono text-xs font-bold uppercase">{acc.currency} · {acc.billingMode}</span>
                        {acc.billingBlocked ? (
                          <span className="rounded-full bg-destructive px-2 py-0.5 font-mono text-[10px] font-bold text-destructive-foreground uppercase">Blocked</span>
                        ) : (
                          <span className="inline-flex items-center gap-1 font-mono text-[10px] font-bold text-success uppercase">
                            <CheckCircle2 className="size-3" /> Good standing
                          </span>
                        )}
                      </div>
                      <p className="mt-3 text-xs text-muted-foreground">Unpaid fees</p>
                      <p className="font-display text-3xl font-extrabold tabular-nums">{formatMoney(acc.unpaidFeeBalance, acc.currency)}</p>
                      <p className="mt-2 text-xs text-muted-foreground">
                        Prepaid credits: <strong className="font-mono text-foreground">{formatMoney(acc.creditBalance, acc.currency)}</strong>
                      </p>
                      {acc.gracePeriodEndsAtUtc && acc.unpaidFeeBalance > 0 && (
                        <p className="mt-1 text-xs text-warning">Grace period ends {formatDateTime(acc.gracePeriodEndsAtUtc)}</p>
                      )}
                    </div>
                  ))}
                </div>
              )}

              {feeAccountQuery.data.settlements.length > 0 && (
                <div className="overflow-x-auto rounded-lg border-2 border-border-strong">
                  <table className="w-full text-sm">
                    <thead className="bg-muted text-left font-mono text-[11px] tracking-wider uppercase">
                      <tr>
                        <th className="px-4 py-2.5">Date</th>
                        <th className="px-4 py-2.5">Type</th>
                        <th className="px-4 py-2.5">Reference</th>
                        <th className="px-4 py-2.5 text-right">Amount</th>
                      </tr>
                    </thead>
                    <tbody className="divide-y divide-border bg-card">
                      {feeAccountQuery.data.settlements.map((s) => (
                        <tr key={s.id}>
                          <td className="px-4 py-2.5 text-xs text-muted-foreground">{formatDateTime(s.occurredAtUtc)}</td>
                          <td className="px-4 py-2.5 font-mono text-xs">{s.source}</td>
                          <td className="px-4 py-2.5 font-mono text-xs">{s.reference}</td>
                          <td className="px-4 py-2.5 text-right font-mono font-bold tabular-nums">{formatMoney(s.amount, s.currency)}</td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              )}
            </div>

            {canManageFinance && (
              <div className="h-fit rounded-lg border-2 border-border-strong bg-card p-5">
                <h3 className="font-display text-lg font-extrabold uppercase">Pay Evently's fees</h3>
                <p className="mt-2 text-sm text-muted-foreground">
                  Fees on sales through your own gateway are invoiced by Evently. To prepay credits or settle a balance, pay the invoice
                  from your billing email; Evently records the payment and the balance updates here.
                </p>
                <p className="mt-3 font-mono text-xs break-all text-muted-foreground">Reference: EVF-{org.id.slice(0, 8).toUpperCase()}</p>
              </div>
            )}
          </div>
        )}
      </section>
    </div>
  )
}
