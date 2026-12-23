import { Link } from "react-router"
import { QrCode } from "lucide-react"

import type { EventDetail } from "@/apps/storefront/features/catalog"
import { EventPoster } from "@/shared/brand/poster"
import { TicketQr } from "./ticket-qr"
import { Skeleton } from "@/shared/ui/skeleton"
import { dateParts, venueOf } from "@/apps/storefront/features/catalog"
import { useI18n } from "@/shared/i18n"
import { formatDateTime } from "@/shared/lib/format"
import { cn } from "@/shared/lib/utils"
/**
 * A wallet-style pass: poster strip, event facts, perforation, QR stub.
 * The QR payload is exactly the ticket code the door scanner checks in.
 */
export function TicketPass({
  code,
  codeVisibleFromUtc,
  ticketTypeName,
  event,
  footer,
  voided = false,
  className,
  style
}: {
  code: string | null
  codeVisibleFromUtc: string
  ticketTypeName: string
  event: EventDetail | null
  footer?: React.ReactNode
  voided?: boolean
  className?: string
  style?: React.CSSProperties
}) {
  const { t } = useI18n()
  const parts = event ? dateParts(event.startAtUtc) : null

  return (
    <article
      className={cn("ticket-edge relative flex flex-col overflow-hidden bg-card [--notch-y:62%]", voided && "opacity-60 grayscale", className)}
      style={style}
    >
      {event ? (
        <Link to={`/events/${event.id}`} className="block">
          <EventPoster event={event} size="sm" className="h-28" />
        </Link>
      ) : (
        <Skeleton className="h-28 rounded-none" />
      )}

      <div className="grid grid-cols-3 gap-3 px-5 pt-4">
        <div className="col-span-3">
          <p className="label-micro">{t("pass.admitOne")} · {ticketTypeName}</p>
          <div className="mt-1 truncate font-display text-xl font-extrabold tracking-tight">{event?.title ?? <Skeleton className="h-6 w-40" />}</div>
        </div>
        <Fact label={t("pass.date")} value={parts ? `${parts.day} ${parts.month}` : "—"} />
        <Fact label={t("pass.doors")} value={parts?.time ?? "—"} />
        <Fact label={t("pass.venue")} value={event ? venueOf(event.location) : "—"} />
      </div>

      <div className="relative my-4 px-3">
        <div className="perforation" />
      </div>

      <div className="flex items-center gap-4 px-5 pb-5">
        {voided ? (
          <p className="text-sm font-bold">{t("customer.ticketVoid")}</p>
        ) : code ? (
          <>
            <TicketQr code={code} className="size-24 shrink-0" />
            <div className="min-w-0">
              <p className="label-micro">{t("pass.code")}</p>
              <p className="mt-1 font-mono text-sm font-bold tracking-wider break-all">{code}</p>
            </div>
          </>
        ) : (
          <>
            <div className="flex size-24 shrink-0 items-center justify-center rounded-md border-2 border-dashed border-border text-muted-foreground">
              <QrCode className="size-10" />
            </div>
            <div className="min-w-0">
              <p className="text-sm font-bold">{t("customer.qrFrom", { at: formatDateTime(codeVisibleFromUtc) })}</p>
              <p className="mt-1 text-xs text-muted-foreground">{t("customer.qrWhy")}</p>
            </div>
          </>
        )}
      </div>

      {voided && (
        <span className="animate-stamp absolute top-24 right-6 rounded-md border-[3px] border-destructive px-3 py-1 font-display text-xl font-extrabold text-destructive uppercase">
          {t("pass.void")}
        </span>
      )}

      {footer && <div className="mt-auto border-t-2 border-dashed border-border px-5 py-3">{footer}</div>}
    </article>
  )
}

function Fact({ label, value }: { label: string; value: string }) {
  return (
    <div className="min-w-0">
      <p className="font-mono text-[9px] tracking-[0.18em] text-muted-foreground uppercase">{label}</p>
      <p className="truncate text-sm font-semibold">{value}</p>
    </div>
  )
}
