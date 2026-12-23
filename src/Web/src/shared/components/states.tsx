import { Link } from "react-router"
import { AlertTriangle, Inbox, RotateCcw } from "lucide-react"

import { Button } from "@/shared/ui/button"
import { Skeleton } from "@/shared/ui/skeleton"
import { Spinner } from "@/shared/ui/spinner"
import { useI18n, type TranslationKey } from "@/shared/i18n"
import { errorMessage } from "@/shared/lib/http"
import { cn } from "@/shared/lib/utils"
export function PageHeader({
  title,
  description,
  actions,
  eyebrow
}: {
  title: React.ReactNode
  description?: React.ReactNode
  actions?: React.ReactNode
  eyebrow?: React.ReactNode
}) {
  return (
    <header className="animate-rise mb-8 flex flex-col gap-5 border-b-2 border-border-strong pb-6 sm:flex-row sm:items-end sm:justify-between">
      <div className="min-w-0">
        {eyebrow && (
          <p className="label-micro mb-3 flex items-center gap-2">
            <span className="inline-block size-2 rounded-full bg-flare" />
            {eyebrow}
          </p>
        )}
        <h1 className="text-display text-4xl sm:text-5xl lg:text-6xl">{title}</h1>
        {description && <p className="mt-3 max-w-xl text-[15px] leading-relaxed text-muted-foreground">{description}</p>}
      </div>
      {actions && <div className="flex flex-wrap items-center gap-2">{actions}</div>}
    </header>
  )
}

export function EmptyState({
  title,
  description,
  actionLabel,
  actionTo,
  icon,
  className
}: {
  title: string
  description?: string
  actionLabel?: string
  actionTo?: string
  icon?: React.ReactNode
  className?: string
}) {
  return (
    <div
      className={cn(
        "animate-rise flex min-h-64 flex-col items-center justify-center gap-3 rounded-lg border-2 border-dashed border-border px-6 py-14 text-center",
        className
      )}
    >
      <div className="flex size-12 -rotate-6 items-center justify-center rounded-md border-2 border-border-strong bg-volt text-volt-ink shadow-hard-sm">
        {icon ?? <Inbox className="size-5" />}
      </div>
      <p className="mt-2 font-display text-2xl font-extrabold tracking-tight">{title}</p>
      {description && <p className="max-w-sm text-sm leading-relaxed text-muted-foreground">{description}</p>}
      {actionLabel && actionTo && (
        <Button asChild className="mt-3">
          <Link to={actionTo}>{actionLabel}</Link>
        </Button>
      )}
    </div>
  )
}

export function LoadingState({ rows = 0, className }: { rows?: number; className?: string }) {
  const { t } = useI18n()

  if (rows > 0) {
    return (
      <div className={cn("grid gap-5 sm:grid-cols-2 lg:grid-cols-3", className)} aria-busy="true" aria-label={t("common.loading")}>
        {Array.from({ length: rows }).map((_, i) => (
          <div key={i} className="overflow-hidden rounded-lg border-2 border-border">
            <Skeleton className="h-40 rounded-none" />
            <div className="space-y-2.5 p-4">
              <Skeleton className="h-3 w-1/3" />
              <Skeleton className="h-5 w-3/4" />
              <Skeleton className="h-3 w-1/2" />
            </div>
          </div>
        ))}
      </div>
    )
  }

  return (
    <div className={cn("flex min-h-48 flex-col items-center justify-center gap-3", className)} aria-busy="true">
      <Spinner className="size-6 text-primary" />
      <p className="label-micro animate-blink">{t("common.loading")}</p>
    </div>
  )
}

export function ErrorState({ error, message, onRetry }: { error?: unknown; message?: string; onRetry?: () => void }) {
  const { t } = useI18n()
  const text = message ?? errorMessage(error)

  return (
    <div className="animate-fade-in flex min-h-48 flex-col items-center justify-center gap-3 rounded-lg border-2 border-destructive/50 bg-destructive/[0.05] px-6 py-10 text-center">
      <div className="flex size-11 items-center justify-center rounded-md bg-destructive text-destructive-foreground">
        <AlertTriangle className="size-5" />
      </div>
      <p className="font-display text-xl font-extrabold tracking-tight">{t("common.thatDidntLoad")}</p>
      <p className="max-w-md text-sm leading-relaxed text-muted-foreground">{text}</p>
      {onRetry && (
        <Button variant="outline" size="sm" onClick={onRetry} className="mt-1">
          <RotateCcw className="size-3.5" /> {t("common.tryAgain")}
        </Button>
      )}
    </div>
  )
}

const statusConfig: Record<string, { tone: string; pulse?: boolean; labelKey: TranslationKey }> = {
  Draft: { tone: "border-border text-muted-foreground", labelKey: "status.Draft" },
  Published: { tone: "border-success/50 bg-success/10 text-success", pulse: true, labelKey: "status.Published" },
  Completed: { tone: "border-border bg-muted text-muted-foreground", labelKey: "status.Completed" },
  Canceled: { tone: "border-destructive/50 bg-destructive/10 text-destructive", labelKey: "status.Canceled" },
  Pending: { tone: "border-warning/50 bg-warning/10 text-warning", pulse: true, labelKey: "status.Pending" },
  Paid: { tone: "border-success/50 bg-success/10 text-success", labelKey: "status.Paid" },
  Refunded: { tone: "border-sky/60 bg-sky/10 text-sky", labelKey: "status.Refunded" },
  PartiallyRefunded: { tone: "border-sky/60 bg-sky/10 text-sky", labelKey: "status.PartiallyRefunded" },
  Expired: { tone: "border-border bg-muted text-muted-foreground", labelKey: "status.Expired" },
  Succeeded: { tone: "border-success/50 bg-success/10 text-success", labelKey: "status.Succeeded" },
  Failed: { tone: "border-destructive/50 bg-destructive/10 text-destructive", labelKey: "status.Failed" },
  Waiting: { tone: "border-warning/50 bg-warning/10 text-warning", pulse: true, labelKey: "status.Waiting" },
  Notified: { tone: "border-success/50 bg-success/10 text-success", labelKey: "status.Notified" },
  TakenDown: { tone: "border-destructive/50 bg-destructive/10 text-destructive", labelKey: "status.TakenDown" },
  Active: { tone: "border-success/50 bg-success/10 text-success", labelKey: "status.Active" },
  Exhausted: { tone: "border-border bg-muted text-muted-foreground", labelKey: "status.Exhausted" },
  PendingVerification: { tone: "border-warning/50 bg-warning/10 text-warning", labelKey: "status.PendingVerification" },
  NeedsAction: { tone: "border-destructive/50 bg-destructive/10 text-destructive", labelKey: "status.NeedsAction" },
  Disabled: { tone: "border-border bg-muted text-muted-foreground", labelKey: "status.Disabled" },
  Open: { tone: "border-warning/50 bg-warning/10 text-warning", labelKey: "status.Open" },
  Reviewing: { tone: "border-warning/50 bg-warning/10 text-warning", labelKey: "status.Reviewing" },
  ResolvedTakedown: { tone: "border-border bg-muted text-muted-foreground", labelKey: "status.ResolvedTakedown" },
  Dismissed: { tone: "border-border bg-muted text-muted-foreground", labelKey: "status.Dismissed" }
}

export function StatusBadge({ status, className }: { status: string; className?: string }) {
  const { t } = useI18n()
  const config = statusConfig[status]

  return (
    <span
      className={cn(
        "inline-flex items-center gap-1.5 rounded-full border-2 px-2.5 py-0.5 font-mono text-[10px] font-semibold tracking-[0.12em] whitespace-nowrap uppercase",
        config?.tone ?? "border-border text-muted-foreground",
        className
      )}
    >
      <span className={cn("size-1.5 rounded-full bg-current", config?.pulse && "animate-blink")} />
      {config ? t(config.labelKey) : status}
    </span>
  )
}

export function PaginationControls({
  page,
  pageSize,
  totalCount,
  onPageChange
}: {
  page: number
  pageSize: number
  totalCount: number
  onPageChange: (page: number) => void
}) {
  const { t } = useI18n()
  const totalPages = Math.max(1, Math.ceil(totalCount / pageSize))

  if (totalCount === 0 || totalPages === 1) {
    return null
  }

  return (
    <nav aria-label={t("common.pagination")} className="mt-10 flex flex-col items-center justify-between gap-3 border-t-2 border-border-strong pt-5 sm:flex-row">
      <p className="font-mono text-xs tracking-wider text-muted-foreground uppercase tabular-nums">
        {t("common.page")} <span className="text-foreground">{page}</span> / {totalPages} · {totalCount} {t("common.total")}
      </p>
      <div className="flex gap-2">
        <Button variant="outline" size="sm" disabled={page <= 1} onClick={() => onPageChange(page - 1)}>
          ← {t("common.prev")}
        </Button>
        <Button variant="outline" size="sm" disabled={page >= totalPages} onClick={() => onPageChange(page + 1)}>
          {t("common.next")} →
        </Button>
      </div>
    </nav>
  )
}

/** Label/value row used in summaries ("Subtotal ........ $89.00"). */
export function SummaryRow({
  label,
  value,
  strong = false,
  className
}: {
  label: React.ReactNode
  value: React.ReactNode
  strong?: boolean
  className?: string
}) {
  return (
    <div className={cn("flex items-baseline justify-between gap-4 text-sm", className)}>
      <span className={strong ? "font-semibold" : "text-muted-foreground"}>{label}</span>
      <span className={cn("text-right font-mono tabular-nums", strong && "font-display text-2xl font-extrabold tracking-tight")}>{value}</span>
    </div>
  )
}
