import { useQueries } from "@tanstack/react-query"
import { ShieldAlert, ShieldCheck, ShieldX } from "lucide-react"

import { EmptyState, ErrorState, LoadingState, PageHeader } from "@/shared/components/states"
import { formatDateTime } from "@/shared/lib/format"
import { cn } from "@/shared/lib/utils"
import { organizationsApi } from "../../shared/api"
import { useCurrentOrg } from "../../shared/org-context"
import type { AuditEntry } from "../../shared/types"

/** "PublishEvent" → "Publish event"; "Platform.SuspendOrganization" → "Evently: suspend organization". */
function describe(action: string): string {
  const platform = action.startsWith("Platform.")
  const words = action.replace("Platform.", "").replace(/([a-z])([A-Z])/g, "$1 $2").toLowerCase()
  const sentence = words.charAt(0).toUpperCase() + words.slice(1)
  return platform ? `Evently staff: ${sentence.toLowerCase()}` : sentence
}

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
  const org = useCurrentOrg()
  const [events, orgEvents, sales] = useQueries({
    queries: [
      { queryKey: ["audit", org.id, "events"], queryFn: ({ signal }: { signal: AbortSignal }) => organizationsApi.auditLog(org.id, signal) },
      { queryKey: ["audit", org.id, "org"], queryFn: ({ signal }: { signal: AbortSignal }) => organizationsApi.orgAuditLog(org.id, signal) },
      { queryKey: ["audit", org.id, "sales"], queryFn: ({ signal }: { signal: AbortSignal }) => organizationsApi.salesAuditLog(org.id, signal) }
    ]
  })

  const emailOf = new Map(org.members.filter((m) => m.userId).map((m) => [m.userId!, m.email]))
  const entries: AuditEntry[] = [...(events.data ?? []), ...(orgEvents.data ?? []), ...(sales.data ?? [])].sort((a, b) =>
    b.occurredAtUtc.localeCompare(a.occurredAtUtc)
  )

  return (
    <div>
      <PageHeader eyebrow={org.name} title="Activity log" description="Who changed what, when — and every refused attempt. Kept append-only on the server." />
      {events.isPending || orgEvents.isPending || sales.isPending ? (
        <LoadingState />
      ) : events.isError ? (
        <ErrorState error={events.error} onRetry={() => void events.refetch()} />
      ) : entries.length === 0 ? (
        <EmptyState title="Nothing yet" description="Changes to events, tiers, promo codes, refunds and the team appear here." />
      ) : (
        <ol className="divide-y-2 divide-border overflow-hidden rounded-lg border-2 border-border-strong bg-card">
          {entries.map((e) => {
            const t = tone[e.outcome] ?? tone.Succeeded
            const who = emailOf.get(e.actorId) ?? (e.action.startsWith("Platform.") ? "Evently staff" : "Someone outside your team")
            return (
              <li key={e.id} className="grid grid-cols-[auto_1fr_auto] items-start gap-4 px-5 py-3">
                <t.icon className={cn("mt-0.5 size-5", t.className)} aria-label={e.outcome} />
                <div className="min-w-0">
                  <p className="font-semibold">{describe(e.action)}</p>
                  <p className="truncate text-xs text-muted-foreground">
                    {who}
                    {e.outcome !== "Succeeded" && <> · {e.outcome.toLowerCase()}</>}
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
