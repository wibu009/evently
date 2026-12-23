import { Link } from "react-router"
import { useQuery } from "@tanstack/react-query"
import { ArrowUpRight, CalendarPlus, CircleDollarSign, Gauge, ScanLine, Ticket } from "lucide-react"

import { EventPoster } from "@/shared/brand/poster"
import { ErrorState, LoadingState, PageHeader, StatusBadge } from "@/shared/components/states"
import { useI18n } from "@/shared/i18n"
import { Button } from "@/shared/ui/button"
import { formatEventDate, formatMoney } from "@/shared/lib/format"
import { organizationsApi, salesApi } from "../../shared/api"
import { useCurrentOrg, useOrg } from "../../shared/org-context"
import { PlanCard } from "../../shared/sales-plan"

function Stat({ label, value, hint }: { label: string; value: React.ReactNode; hint?: React.ReactNode }) {
  return (
    <div className="rounded-lg border-2 border-border-strong bg-card p-5">
      <p className="label-micro">{label}</p>
      <p className="mt-2 font-display text-3xl font-extrabold tracking-tight whitespace-nowrap tabular-nums 2xl:text-4xl">{value}</p>
      {hint && <p className="mt-1 text-xs text-muted-foreground">{hint}</p>}
    </div>
  )
}

/** The organization at a glance: money this year, what's live, what's next. */
export function OverviewPage() {
  const { t } = useI18n()
  const org = useCurrentOrg()
  const { can } = useOrg()
  const year = new Date().getFullYear()

  const events = useQuery({ queryKey: ["org-events", org.id], queryFn: ({ signal }) => organizationsApi.events(org.id, signal) })
  const revenue = useQuery({
    queryKey: ["revenue", org.id, year],
    queryFn: ({ signal }) => salesApi.revenue(org.id, year, signal),
    enabled: can("ViewSales")
  })

  if (events.isPending) return <LoadingState rows={3} />
  if (events.isError) return <ErrorState error={events.error} onRetry={() => void events.refetch()} />

  const now = Date.now()
  const live = events.data.filter((e) => e.status === "Published" && new Date(e.endAtUtc ?? e.startAtUtc).getTime() > now)
  const drafts = events.data.filter((e) => e.status === "Draft")
  const upcoming = [...live].sort((a, b) => a.startAtUtc.localeCompare(b.startAtUtc)).slice(0, 5)
  const main = revenue.data?.currencies[0]

  return (
    <div>
      <PageHeader
        eyebrow={org.name}
        title={t("studio.overviewTitle")}
        description={t("studio.overview.description")}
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

      <div className="grid gap-4 sm:grid-cols-2 2xl:grid-cols-4">
        <Stat label={t("studio.overview.onSale")} value={live.length} hint={t("studio.overview.drafts", { count: drafts.length })} />
        {can("ViewSales") && (
          <>
            <Stat label={t("studio.overview.gross", { year })} value={main ? formatMoney(main.gross, main.currency) : "—"} hint={main ? t("studio.overview.tickets", { count: main.ticketsSold }) : t("studio.overview.noSales")} />
            <Stat label={t("studio.sales.youKeep")} value={main ? formatMoney(main.net, main.currency) : "—"} hint={main ? t("studio.overview.fees", { amount: formatMoney(main.fees, main.currency) }) : undefined} />
            <Stat
              label={t("studio.overview.allowance")}
              value={main ? formatMoney(main.freeAllowanceRemaining, main.currency) : revenue.data ? formatMoney(revenue.data.feePlan.freeRevenueThresholdPerYear, revenue.data.feePlan.currency) : "—"}
              hint={t("studio.overview.allowanceHint")}
            />
          </>
        )}
      </div>

      {can("ManageEvents") && (
        <div className="mt-4">
          <PlanCard organizationId={org.id} currency={main?.currency} />
        </div>
      )}

      <section className="mt-12">
        <div className="mb-4 flex items-end justify-between">
          <h2 className="text-display text-3xl uppercase">{t("studio.overview.next")}</h2>
          <Link to="/events" className="font-mono text-xs font-semibold tracking-wider uppercase hover:underline">{t("studio.sales.allEvents")}</Link>
        </div>
        {upcoming.length === 0 ? (
          <div className="rounded-lg border-2 border-dashed p-10 text-center">
            <p className="font-display text-2xl font-extrabold">{t("studio.overview.nothing")}</p>
            <p className="mt-2 text-sm text-muted-foreground">{t("studio.overview.nothingDesc")}</p>
          </div>
        ) : (
          <ul className="divide-y-2 divide-border overflow-hidden rounded-lg border-2 border-border-strong bg-card">
            {upcoming.map((event) => (
              // Phones: the actions move under the title instead of squeezing it to nothing.
              <li key={event.id} className="grid grid-cols-[4.5rem_1fr] items-center gap-x-4 pr-4 sm:grid-cols-[5rem_1fr_auto]">
                <EventPoster event={event} size="sm" showTitle={false} showMeta={false} className="row-span-2 h-full min-h-20 sm:row-span-1" />
                <div className="min-w-0 pt-3 sm:py-3">
                  <p className="truncate font-display text-lg font-extrabold">{event.title}</p>
                  <p className="text-sm text-muted-foreground">{formatEventDate(event.startAtUtc, event.endAtUtc)}</p>
                </div>
                <div className="flex flex-wrap items-center gap-2 pt-2 pb-3 sm:flex-nowrap sm:py-0">
                  <StatusBadge status={event.status} />
                  {can("CheckIn") && (
                    <Button asChild variant="outline" size="sm">
                      <Link to={`/door?event=${event.id}`}>
                        <ScanLine /> {t("studio.nav.door")}
                      </Link>
                    </Button>
                  )}
                  {can("ManageEvents") && (
                    <Button asChild variant="ghost" size="icon-sm" aria-label={t("studio.overview.edit", { title: event.title })}>
                      <Link to={`/events/${event.id}`}>
                        <ArrowUpRight />
                      </Link>
                    </Button>
                  )}
                </div>
              </li>
            ))}
          </ul>
        )}
      </section>

      {can("ViewSales") && main && main.events.length > 0 && (
        <section className="mt-12">
          <h2 className="text-display mb-4 flex items-center gap-2 text-3xl uppercase">
            <CircleDollarSign className="size-6" /> {t("studio.overview.best")}
          </h2>
          <div className="grid gap-4 sm:grid-cols-2 lg:grid-cols-3">
            {main.events.slice(0, 3).map((e) => (
              <div key={e.eventId} className="rounded-lg border-2 border-border-strong bg-card p-5">
                <p className="truncate font-bold">{e.title}</p>
                <p className="mt-2 font-mono text-2xl font-bold tabular-nums">{formatMoney(e.net, main.currency)}</p>
                <p className="flex items-center gap-1 text-xs text-muted-foreground">
                  <Ticket className="size-3" /> {t("studio.overview.tickets", { count: e.ticketsSold })} · <Gauge className="size-3" /> {t("studio.overview.fee", { amount: formatMoney(e.fees, main.currency) })}
                </p>
              </div>
            ))}
          </div>
        </section>
      )}
    </div>
  )
}
