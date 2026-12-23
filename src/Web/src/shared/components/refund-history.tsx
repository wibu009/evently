import { useI18n, type TranslationKey } from "@/shared/i18n"
import { formatDateTime, formatMoney } from "@/shared/lib/format"
import { cn } from "@/shared/lib/utils"

/** One refund of an order, as both the buyer and the organizer see it. */
export interface RefundHistoryItem {
  id: string
  origin: string
  status: string
  amount: number
  currency: string
  tickets: number
  reason: string | null
  /** The organizer's answer to a request. */
  note: string | null
  createdAtUtc: string
  completedAtUtc: string | null
}

const STATUS: Record<string, { key: TranslationKey; tone: string }> = {
  Requested: { key: "refunds.status.Requested", tone: "border-warning text-warning" },
  Declined: { key: "refunds.status.Declined", tone: "border-destructive text-destructive" },
  Processing: { key: "refunds.status.Processing", tone: "border-sky text-sky" },
  SellerMustPay: { key: "refunds.status.SellerMustPay", tone: "border-warning text-warning" },
  Completed: { key: "refunds.status.Completed", tone: "border-success text-success" },
  Superseded: { key: "refunds.status.Superseded", tone: "border-border text-muted-foreground" }
}

const ORIGIN: Record<string, TranslationKey> = {
  Buyer: "refunds.origin.Buyer",
  Organizer: "refunds.origin.Organizer",
  EventCanceled: "refunds.origin.EventCanceled",
  EventTakenDown: "refunds.origin.EventTakenDown",
  LatePayment: "refunds.origin.LatePayment",
  Gateway: "refunds.origin.Gateway",
  Dispute: "refunds.origin.Dispute"
}

export function RefundHistory({ items, explain }: { items: RefundHistoryItem[]; explain?: (item: RefundHistoryItem) => string | null }) {
  const { t } = useI18n()

  return (
    <ul className="divide-y-2 divide-border">
      {items.map((item) => {
        const status = STATUS[item.status]
        const more = explain?.(item)
        return (
          <li key={item.id} className="space-y-1.5 py-3 first:pt-0 last:pb-0">
            <div className="flex flex-wrap items-center justify-between gap-2">
              <span className={cn("rounded-full border-2 px-2.5 py-0.5 text-xs font-semibold", status?.tone)}>{status ? t(status.key) : item.status}</span>
              <span className="font-mono text-sm font-bold tabular-nums">{formatMoney(item.amount, item.currency)}</span>
            </div>
            <p className="text-xs text-muted-foreground">
              {ORIGIN[item.origin] ? t(ORIGIN[item.origin]) : item.origin} · {formatDateTime(item.completedAtUtc ?? item.createdAtUtc)}
              {item.tickets > 0 && ` · ${t("refunds.ticketCount", { count: item.tickets })}`}
            </p>
            {item.reason && <p className="text-xs break-words">{t("refunds.reasonGiven", { reason: item.reason })}</p>}
            {item.note && <p className="text-xs break-words">{t("refunds.noteGiven", { note: item.note })}</p>}
            {more && <p className="text-sm leading-relaxed">{more}</p>}
          </li>
        )
      })}
    </ul>
  )
}
