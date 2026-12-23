import { useQueries } from "@tanstack/react-query"
import { ShieldAlert, ShieldCheck, ShieldX } from "lucide-react"

import { EmptyState, ErrorState, LoadingState, PageHeader } from "@/shared/components/states"
import { useI18n } from "@/shared/i18n"
import { formatDateTime } from "@/shared/lib/format"
import { cn } from "@/shared/lib/utils"
import { organizationsApi } from "../../shared/api"
import { useCurrentOrg } from "../../shared/org-context"
import type { AuditEntry } from "../../shared/types"
import { describeAction, isStaffAction } from "./audit-text"

const tone = {
  Succeeded: { icon: ShieldCheck, className: "text-success" },
  Failed: { icon: ShieldX, className: "text-warning" },
  Denied: { icon: ShieldAlert, className: "text-destructive" }
} as const

/**
 * Everything done in the organization, including attempts that were refused — a denied attempt by
 * someone outside the team shows up here too.
 */
export function ActivityPage() {
  const { t } = useI18n()
  const org = useCurrentOrg()
  const [events, orgEvents, sales] = useQueries({
    queries: [
      { queryKey: ["audit", org.id, "events"], queryFn: ({ signal }: { signal: AbortSignal }) => organizationsApi.auditLog(org.id, signal) },
      { queryKey: ["audit", org.id, "org"], queryFn: ({ signal }: { signal: AbortSignal }) => organizationsApi.orgAuditLog(org.id, signal) },
      { queryKey: ["audit", org.id, "sales"], queryFn: ({ signal }: { signal: AbortSignal }) => organizationsApi.salesAuditLog(org.id, signal) }
    ]
  })

  // A log that failed to load must not look like a quiet week.
  const failed = [events, orgEvents, sales].find((log) => log.isError)
  const emailOf = new Map(org.members.filter((m) => m.userId).map((m) => [m.userId!, m.email]))
  const entries: AuditEntry[] = [...(events.data ?? []), ...(orgEvents.data ?? []), ...(sales.data ?? [])].sort((a, b) =>
    b.occurredAtUtc.localeCompare(a.occurredAtUtc)
  )

  return (
    <div>
      <PageHeader eyebrow={org.name} title={t("studio.nav.activity")} description={t("studio.activity.description")} />
      {events.isPending || orgEvents.isPending || sales.isPending ? (
        <LoadingState />
      ) : failed ? (
        <ErrorState error={failed.error} onRetry={() => void failed.refetch()} />
      ) : entries.length === 0 ? (
        <EmptyState title={t("studio.activity.none")} description={t("studio.activity.noneDesc")} />
      ) : (
        <ol className="divide-y-2 divide-border overflow-hidden rounded-lg border-2 border-border-strong bg-card">
          {entries.map((e) => {
            const mark = tone[e.outcome] ?? tone.Succeeded
            const who = emailOf.get(e.actorId) ?? t(isStaffAction(e.action) ? "studio.activity.staff" : "studio.activity.outsider")
            return (
              <li key={e.id} className="grid grid-cols-[auto_1fr_auto] items-start gap-4 px-5 py-3">
                <mark.icon className={cn("mt-0.5 size-5", mark.className)} aria-label={t(`studio.activity.outcome.${e.outcome}`)} />
                <div className="min-w-0">
                  <p className="font-semibold">{describeAction(e.action, t)}</p>
                  <p className="truncate text-xs text-muted-foreground">
                    {who}
                    {e.outcome !== "Succeeded" && <> · {t(`studio.activity.outcome.${e.outcome}`)}</>}
                    {e.detail && <> · {e.detail}</>}
                  </p>
                </div>
                <time className="font-mono text-[11px] whitespace-nowrap text-muted-foreground" dateTime={e.occurredAtUtc}>
                  {formatDateTime(e.occurredAtUtc)}
                </time>
              </li>
            )
          })}
        </ol>
      )}
    </div>
  )
}
