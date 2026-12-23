import { useQuery } from "@tanstack/react-query"
import { CheckCircle2 } from "lucide-react"

import { EmptyState, ErrorState, LoadingState, PageHeader } from "@/shared/components/states"
import { useI18n, type TranslationKey } from "@/shared/i18n"
import { formatDateTime, formatMoney } from "@/shared/lib/format"
import { feeAccountApi, organizationsApi } from "../../shared/api"
import { useCurrentOrg, useOrg } from "../../shared/org-context"
import { PaymentGateways } from "./payment-gateways"

/** Values a newer server may add are shown as they are. */
const BILLING_MODES: Record<string, TranslationKey> = {
  MonthlyInvoice: "studio.payments.mode.MonthlyInvoice",
  PrepaidCredits: "studio.payments.mode.PrepaidCredits"
}

const SETTLEMENT_SOURCES: Record<string, TranslationKey> = {
  AutoSplit: "studio.payments.source.AutoSplit",
  InvoicePayment: "studio.payments.source.InvoicePayment",
  CreditTopUp: "studio.payments.source.CreditTopUp"
}

export function PaymentsPage() {
  const { t } = useI18n()
  const nameOf = (names: Record<string, TranslationKey>, value: string) => (names[value] ? t(names[value]) : value)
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
        eyebrow={t("studio.payments.eyebrow")}
        title={t("studio.payments.title")}
        description={t("studio.payments.description")}
      />

      <section aria-label={t("studio.payments.gateways")}>
        <PaymentGateways orgId={org.id} sellerCountry={sellerQuery.data?.seller?.countryCode} canManage={canManageConnections} />
      </section>

      <section aria-labelledby="fee-account-heading" className="border-t-2 border-border-strong pt-8">
        <div className="mb-4">
          <h2 id="fee-account-heading" className="text-display text-2xl uppercase">
            {t("studio.payments.feeAccount")}
          </h2>
          <p className="mt-1 text-sm text-muted-foreground">
            {t("studio.payments.feeAccountDesc")}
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
                <EmptyState title={t("studio.payments.noFees")} description={t("studio.payments.noFeesDesc")} />
              ) : (
                <div className="grid gap-4 sm:grid-cols-2">
                  {feeAccountQuery.data.accounts.map((acc) => (
                    <div key={acc.id} className="rounded-lg border-2 border-border-strong bg-card p-5">
                      <div className="flex items-center justify-between">
                        <span className="font-mono text-xs font-bold uppercase">{acc.currency} · {nameOf(BILLING_MODES, acc.billingMode)}</span>
                        {acc.billingBlocked ? (
                          <span className="rounded-full bg-destructive px-2 py-0.5 font-mono text-[10px] font-bold text-destructive-foreground uppercase">{t("studio.payments.blocked")}</span>
                        ) : (
                          <span className="inline-flex items-center gap-1 font-mono text-[10px] font-bold text-success uppercase">
                            <CheckCircle2 className="size-3" /> {t("studio.payments.good")}
                          </span>
                        )}
                      </div>
                      <p className="mt-3 text-xs text-muted-foreground">{t("studio.payments.unpaid")}</p>
                      <p className="font-display text-3xl font-extrabold tabular-nums">{formatMoney(acc.unpaidFeeBalance, acc.currency)}</p>
                      <p className="mt-2 text-xs text-muted-foreground">
                        {t("studio.payments.credits")}: <strong className="font-mono text-foreground">{formatMoney(acc.creditBalance, acc.currency)}</strong>
                      </p>
                      {acc.gracePeriodEndsAtUtc && acc.unpaidFeeBalance > 0 && (
                        <p className="mt-1 text-xs text-warning">{t("studio.payments.grace", { at: formatDateTime(acc.gracePeriodEndsAtUtc) })}</p>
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
                        <th className="px-4 py-2.5">{t("studio.payments.date")}</th>
                        <th className="px-4 py-2.5">{t("studio.payments.type")}</th>
                        <th className="px-4 py-2.5">{t("studio.payments.reference")}</th>
                        <th className="px-4 py-2.5 text-right">{t("studio.payments.amount")}</th>
                      </tr>
                    </thead>
                    <tbody className="divide-y divide-border bg-card">
                      {feeAccountQuery.data.settlements.map((s) => (
                        <tr key={s.id}>
                          <td className="px-4 py-2.5 text-xs text-muted-foreground">{formatDateTime(s.occurredAtUtc)}</td>
                          <td className="px-4 py-2.5 text-xs">{nameOf(SETTLEMENT_SOURCES, s.source)}</td>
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
                <h3 className="font-display text-lg font-extrabold uppercase">{t("studio.payments.payFees")}</h3>
                <p className="mt-2 text-sm text-muted-foreground">
                  {t("studio.payments.payFeesDesc")}
                </p>
                <p className="mt-3 font-mono text-xs break-all text-muted-foreground">{t("studio.payments.reference")}: EVF-{org.id.slice(0, 8).toUpperCase()}</p>
              </div>
            )}
          </div>
        )}
      </section>
    </div>
  )
}
