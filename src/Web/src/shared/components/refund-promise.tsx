import { refundPromise } from "@/shared/events"
import { useI18n } from "@/shared/i18n"
import { formatDateTime } from "@/shared/lib/format"

/** The refund rule of an event in one line, shown before anybody pays. */
export function RefundPromise({ event }: { event: { refundPolicy: string; startAtUtc: string } }) {
  const { t } = useI18n()
  const { key, untilUtc } = refundPromise(event.refundPolicy, event.startAtUtc)

  return <span>{untilUtc ? t(key, { at: formatDateTime(untilUtc) }) : t(key)}</span>
}
