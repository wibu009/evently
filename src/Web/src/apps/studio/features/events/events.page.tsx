import { useState } from "react"
import { Link } from "react-router"
import { useQuery } from "@tanstack/react-query"
import { CalendarPlus, ExternalLink, ScanLine } from "lucide-react"

import { EventPoster } from "@/shared/brand/poster"
import { EmptyState, ErrorState, LoadingState, PageHeader, StatusBadge } from "@/shared/components/states"
import { Button } from "@/shared/ui/button"
import { useI18n, type TranslationKey } from "@/shared/i18n"
import { config } from "@/shared/lib/config"
import { formatEventDate } from "@/shared/lib/format"
import { cn } from "@/shared/lib/utils"
import { organizationsApi } from "../../shared/api"
import { useCurrentOrg, useOrg } from "../../shared/org-context"

const FILTERS = {
  All: "common.all",
  Draft: "status.Draft",
  Published: "status.Published",
  Completed: "status.Completed",
  Canceled: "status.Canceled"
} as const satisfies Record<string, TranslationKey>

type Filter = keyof typeof FILTERS
const filters = Object.keys(FILTERS) as Filter[]

export function EventsPage() {
  const { t } = useI18n()
  const org = useCurrentOrg()
  const { can } = useOrg()
  const [filter, setFilter] = useState<Filter>("All")
  const events = useQuery({ queryKey: ["org-events", org.id], queryFn: ({ signal }) => organizationsApi.events(org.id, signal) })

  const rows = (events.data ?? []).filter((e) => filter === "All" || e.status === filter)

  return (
    <div>
      <PageHeader
        eyebrow={org.name}
        title={t("studio.eventsTitle")}
        description={t("studio.events.description")}
        actions={
          can("ManageEvents") ? (
            <Button asChild variant="volt">
              <Link to="/events/new">
                <CalendarPlus /> {t("studio.newEvent")}
              </Link>
            </Button>
          ) : undefined
        }
      />

      <div className="mb-6 flex flex-wrap gap-2" role="tablist" aria-label={t("studio.events.filter")}>
        {filters.map((f) => (
          <button
            key={f}
            type="button"
            role="tab"
            aria-selected={filter === f}
            onClick={() => setFilter(f)}
            className={cn(
              "rounded-full border-2 px-3.5 py-1.5 text-[13px] font-semibold",
              filter === f ? "border-border-strong bg-foreground text-background" : "border-border text-muted-foreground hover:border-border-strong"
            )}
          >
            {t(FILTERS[f])}
          </button>
        ))}
      </div>

      {events.isPending ? (
        <LoadingState rows={4} />
      ) : events.isError ? (
        <ErrorState error={events.error} onRetry={() => void events.refetch()} />
      ) : rows.length === 0 ? (
        <EmptyState title={t("studio.events.none")} description={t("studio.events.noneDesc")} actionLabel={can("ManageEvents") ? t("studio.newEvent") : undefined} actionTo="/events/new" />
      ) : (
        <ul className="grid gap-4 lg:grid-cols-2">
          {rows.map((event) => (
            <li key={event.id} className="flex overflow-hidden rounded-lg border-2 border-border-strong bg-card">
              <EventPoster event={event} size="sm" showTitle={false} className="w-24 shrink-0 border-r-2 border-border-strong sm:w-28" />
              <div className="flex min-w-0 flex-1 flex-col gap-2 p-4">
                {/* The badge drops under the title when both don't fit, instead of squeezing the title to one word per line. */}
                <div className="flex flex-wrap items-start justify-between gap-x-2 gap-y-1.5">
                  <p className="min-w-0 flex-[1_1_11rem] font-display text-lg leading-tight font-extrabold [overflow-wrap:anywhere]">{event.title}</p>
                  <StatusBadge status={event.status} />
                </div>
                <p className="text-sm text-muted-foreground">{formatEventDate(event.startAtUtc, event.endAtUtc)}</p>
                <p className="truncate text-sm text-muted-foreground">{event.location}</p>
                <div className="mt-auto flex flex-wrap gap-2 pt-2">
                  {can("ManageEvents") && (
                    <Button asChild size="sm">
                      <Link to={`/events/${event.id}`}>{t("common.edit")}</Link>
                    </Button>
                  )}
                  {can("CheckIn") && event.status === "Published" && (
                    <Button asChild size="sm" variant="outline">
                      <Link to={`/door?event=${event.id}`}>
                        <ScanLine /> {t("studio.nav.door")}
                      </Link>
                    </Button>
                  )}
                  {event.status === "Published" && (
                    <Button asChild size="sm" variant="ghost">
                      <a href={`${config.storefrontUrl}/events/${event.id}`} target="_blank" rel="noreferrer">
                        <ExternalLink /> {t("studio.events.view")}
                      </a>
                    </Button>
                  )}
                </div>
              </div>
            </li>
          ))}
        </ul>
      )}
    </div>
  )
}
