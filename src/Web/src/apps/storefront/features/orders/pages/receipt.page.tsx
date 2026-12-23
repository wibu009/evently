import { Link, useParams } from "react-router"
import { useQuery } from "@tanstack/react-query"
import { ArrowLeft, Printer } from "lucide-react"

import { EmptyState, ErrorState, LoadingState, StatusBadge } from "@/shared/components/states"
import { useI18n } from "@/shared/i18n"
import { ApiError } from "@/shared/lib/http"
import { Button } from "@/shared/ui/button"
import { countryName } from "@/shared/lib/countries"
import { formatDateTime, formatDateTimeInZone, formatMoney } from "@/shared/lib/format"
import { ordersApi } from "../api"
import type { ReceiptParty } from "../types"

function Party({ label, party }: { label: string; party: ReceiptParty | null }) {
  const { t } = useI18n()

  return (
    <div className="min-w-0">
      <p className="label-micro mb-1">{label}</p>
      {party ? (
        <address className="text-sm not-italic">
          <strong className="block">{party.legalName}</strong>
          {party.tradingName && party.tradingName !== party.legalName && <span className="block text-muted-foreground">{party.tradingName}</span>}
          <span className="block whitespace-pre-line">{party.address}</span>
          <span className="block">{countryName(party.countryCode)}</span>
          {party.taxId && <span className="block font-mono text-xs">{t("receipt.taxId", { id: party.taxId })}</span>}
        </address>
      ) : (
        <p className="text-sm text-muted-foreground">{t("receipt.updating")}</p>
      )}
    </div>
  )
}

/**
 * The fan's receipt. The organizer is the seller of record, so the receipt is issued in its name; Evently appears
 * only as the marketplace that collected the payment for the seller.
 */
export function ReceiptPage() {
  const { t } = useI18n()
  const { orderId = "" } = useParams()
  const receipt = useQuery({ queryKey: ["receipt", orderId], queryFn: ({ signal }) => ordersApi.receipt(orderId, signal), enabled: orderId.length > 0 })

  if (receipt.isPending) return <LoadingState rows={3} />
  if (receipt.isError) {
    if (receipt.error instanceof ApiError && receipt.error.status === 409) {
      return (
        <EmptyState
          title={t("receipt.none")}
          description={t("receipt.noneDesc")}
          actionLabel={t("receipt.back")}
          actionTo={`/orders/${orderId}`}
        />
      )
    }

    return <ErrorState error={receipt.error} onRetry={() => void receipt.refetch()} />
  }

  const r = receipt.data
  const seller = r.seller?.legalName ?? t("payment.theOrganizer")
  const marketplace = r.marketplace.legalName || "Evently"

  return (
    <article className="mx-auto max-w-3xl print:max-w-none print:text-black">
      <div className="mb-6 flex flex-wrap items-center justify-between gap-3 print:hidden">
        <Button asChild variant="ghost" size="sm" className="-ml-2">
          <Link to={`/orders/${r.orderId}`}>
            <ArrowLeft /> {t("orders.order")}
          </Link>
        </Button>
        <Button variant="volt" size="sm" onClick={() => window.print()}>
          <Printer /> {t("receipt.print")}
        </Button>
      </div>

      <div className="rounded-lg border-2 border-border-strong bg-card p-6 sm:p-8 print:border-0 print:p-0">
        <header className="flex flex-wrap items-start justify-between gap-4 border-b-2 border-border-strong pb-6">
          <div>
            <p className="label-micro">{t("orders.receipt")}</p>
            <h1 className="font-mono text-2xl font-bold">{r.receiptNumber}</h1>
            <p className="mt-1 text-sm text-muted-foreground">
              {t("receipt.ordered", { at: formatDateTimeInZone(r.orderedAtUtc, r.timeZone) })}
              {r.paidAtUtc && <> · {t("receipt.paid", { at: formatDateTimeInZone(r.paidAtUtc, r.timeZone) })}</>} ({r.timeZone.replaceAll("_", " ")})
            </p>
          </div>
          <StatusBadge status={r.status} className="text-xs" />
        </header>

        <div className="grid gap-6 border-b-2 border-border-strong py-6 sm:grid-cols-3">
          <Party label={t("receipt.soldBy")} party={r.seller} />
          <div className="min-w-0">
            <p className="label-micro mb-1">{t("receipt.billTo")}</p>
            <p className="text-sm">
              <strong className="block">{r.buyer.name}</strong>
              <span className="text-muted-foreground [overflow-wrap:anywhere]">{r.buyer.email}</span>
            </p>
          </div>
          <Party label={t("receipt.marketplace")} party={r.marketplace} />
        </div>

        <div className="overflow-x-auto">
          <table className="w-full min-w-[32rem] text-sm">
            <thead className="text-left font-mono text-[11px] tracking-wider text-muted-foreground uppercase">
              <tr>
                <th className="py-3 pr-3">{t("receipt.item")}</th>
                <th className="px-3 py-3 text-right">{t("receipt.qty")}</th>
                <th className="px-3 py-3 text-right">{t("receipt.unit")}</th>
                <th className="py-3 pl-3 text-right">{t("receipt.amount")}</th>
              </tr>
            </thead>
            <tbody className="divide-y divide-border tabular-nums">
              {r.lines.map((l, i) => (
                <tr key={i}>
                  <td className="py-3 pr-3">
                    <p className="font-semibold">
                      {l.eventTitle} — {l.ticketType}
                    </p>
                    <p className="text-xs text-muted-foreground">
                      {formatDateTime(l.eventStartsAtUtc)} · {l.venue}
                    </p>
                  </td>
                  <td className="px-3 py-3 text-right">{l.quantity}</td>
                  <td className="px-3 py-3 text-right font-mono">{formatMoney(l.unitPrice, r.currency)}</td>
                  <td className="py-3 pl-3 text-right font-mono">{formatMoney(l.amount, r.currency)}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>

        <dl className="ml-auto mt-4 max-w-xs space-y-1 border-t-2 border-border-strong pt-4 text-sm tabular-nums">
          <div className="flex justify-between">
            <dt>{t("orders.subtotal")}</dt>
            <dd className="font-mono">{formatMoney(r.subtotal, r.currency)}</dd>
          </div>
          {r.discount > 0 && (
            <div className="flex justify-between">
              <dt>{t("receipt.discount")}</dt>
              <dd className="font-mono">−{formatMoney(r.discount, r.currency)}</dd>
            </div>
          )}
          <div className="flex justify-between text-base font-bold">
            <dt>{t("receipt.totalPaid")}</dt>
            <dd className="font-mono">{formatMoney(r.total, r.currency)}</dd>
          </div>
          {r.refunded > 0 && (
            <div className="flex justify-between text-muted-foreground">
              <dt>{t("receipt.refunded")}</dt>
              <dd className="font-mono">−{formatMoney(r.refunded, r.currency)}</dd>
            </div>
          )}
        </dl>

        <footer className="mt-8 space-y-1 text-xs text-muted-foreground">
          <p>
            {r.directToSeller
              ? t("receipt.direct", { seller, provider: r.paymentProvider?.toUpperCase() ?? t("receipt.sellerGateway"), marketplace })
              : t("receipt.viaMarketplace", { seller, marketplace })}
          </p>
          {r.seller?.vatRegistered ? (
            <p>{t("receipt.vat")}</p>
          ) : (
            <p>{t("receipt.noVat")}</p>
          )}
          {r.paymentReference && <p className="font-mono">{t("receipt.reference", { id: r.paymentReference })}</p>}
        </footer>
      </div>
    </article>
  )
}
