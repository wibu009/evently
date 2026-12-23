import { useEffect, useMemo, useRef, useState } from "react"
import { useSearchParams } from "react-router"
import { useInfiniteQuery, useQuery } from "@tanstack/react-query"
import { CalendarX2, Percent, Search, X } from "lucide-react"

import { categoriesApi, eventsApi, type BrowseParams } from "../api"
import { EventCard, EventRail } from "../event-card"
import { getWhenFilters, parseWhen, whenRange } from "@/shared/events"
import type { RailKey } from "@/shared/events"
import { EmptyState, ErrorState } from "@/shared/components/states"
import { useI18n } from "@/shared/i18n"
import { Button } from "@/shared/ui/button"
import { Skeleton } from "@/shared/ui/skeleton"
import { cn } from "@/shared/lib/utils"

const railAccent: Record<RailKey, "volt" | "flare" | "sky"> = {
  hot: "flare",
  "selling-fast": "flare",
  weekend: "volt",
  deals: "sky",
  new: "volt",
  soon: "sky"
}

const railFilter: Partial<Record<RailKey, string>> = {
  deals: "?deals=1#browse",
  new: "?sort=newest#browse",
  weekend: "?when=week#browse"
}

function Chip({ active, onClick, children }: { active: boolean; onClick: () => void; children: React.ReactNode }) {
  return (
    <button
      type="button"
      aria-pressed={active}
      onClick={onClick}
      className={cn(
        "flex items-center gap-1.5 rounded-full border-2 px-3.5 py-1.5 text-[13px] font-semibold whitespace-nowrap transition-all",
        active ? "border-border-strong bg-foreground text-background" : "border-border text-muted-foreground hover:border-border-strong hover:text-foreground"
      )}
    >
      {children}
    </button>
  )
}

function CardSkeletons({ count = 8 }: { count?: number }) {
  return (
    <>
      {Array.from({ length: count }).map((_, i) => (
        <Skeleton key={i} className="aspect-[4/5] rounded-lg" />
      ))}
    </>
  )
}

/** Curated rails: what's hot, going fast, this weekend, on sale, just announced. */
function Rails() {
  const { t } = useI18n()
  const discovery = useQuery({
    queryKey: ["discover"],
    queryFn: ({ signal }) => eventsApi.discover(signal),
    staleTime: 60_000
  })

  if (discovery.isPending) {
    return (
      <div className="flex gap-4 overflow-hidden">
        {Array.from({ length: 4 }).map((_, i) => (
          <Skeleton key={i} className="aspect-[4/5] w-72 shrink-0 rounded-lg" />
        ))}
      </div>
    )
  }

  if (discovery.isError) {
    return <ErrorState error={discovery.error} onRetry={() => void discovery.refetch()} />
  }

  const railCopy: Record<RailKey, { title: string; subtitle: string }> = {
    hot: { title: t("catalog.rails.hotTitle"), subtitle: t("catalog.rails.hotSubtitle") },
    "selling-fast": { title: t("catalog.rails.sellingFastTitle"), subtitle: t("catalog.rails.sellingFastSubtitle") },
    weekend: { title: t("catalog.rails.weekendTitle"), subtitle: t("catalog.rails.weekendSubtitle") },
    deals: { title: t("catalog.rails.dealsTitle"), subtitle: t("catalog.rails.dealsSubtitle") },
    new: { title: t("catalog.rails.newTitle"), subtitle: t("catalog.rails.newSubtitle") },
    soon: { title: t("catalog.rails.soonTitle"), subtitle: t("catalog.rails.soonSubtitle") }
  }

  return (
    <div className="space-y-14">
      {discovery.data.rails.map((rail) => {
        const copy = railCopy[rail.key]
        return (
          <EventRail
            key={rail.key}
            title={copy?.title ?? rail.title}
            subtitle={copy?.subtitle ?? rail.subtitle}
            events={rail.events}
            accent={railAccent[rail.key]}
            seeAllHref={railFilter[rail.key]}
          />
        )
      })}
    </div>
  )
}

/**
 * Search with infinite scroll. Pages are fetched by cursor (keyset), never by offset: scrolling
 * stays fast on page 50 and nothing repeats or vanishes while organizers publish.
 */
function Browse() {
  const [params, setParams] = useSearchParams()
  const q = params.get("q") ?? ""
  const categoryId = params.get("category") ?? ""
  const when = parseWhen(params.get("when"))
  const deals = params.get("deals") === "1"
  const sort = params.get("sort") === "newest" ? "newest" : "soonest"
  const [term, setTerm] = useState(q)
  const sentinel = useRef<HTMLDivElement>(null)

  useEffect(() => setTerm(q), [q])

  // Debounced search-as-you-type.
  useEffect(() => {
    if (term === q) return
    const id = window.setTimeout(() => update({ q: term.trim() || null }), 300)
    return () => window.clearTimeout(id)
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [term])

  function update(patch: Record<string, string | null>) {
    const next = new URLSearchParams(params)
    for (const [key, value] of Object.entries(patch)) {
      if (value === null || value === "") next.delete(key)
      else next.set(key, value)
    }
    setParams(next, { replace: true })
  }

  const range = useMemo(() => whenRange(when), [when])
  const filters: BrowseParams = { search: q || undefined, categoryId: categoryId || undefined, from: range.startDate, to: range.endDate, deals, sort }

  const categories = useQuery({ queryKey: ["categories"], queryFn: ({ signal }) => categoriesApi.list(signal), staleTime: 5 * 60_000 })

  const results = useInfiniteQuery({
    queryKey: ["browse", filters],
    queryFn: ({ pageParam, signal }) => eventsApi.browse({ ...filters, cursor: pageParam }, signal),
    initialPageParam: null as string | null,
    getNextPageParam: (last) => last.nextCursor,
    staleTime: 30_000
  })

  const { hasNextPage, isFetchingNextPage, fetchNextPage } = results
  useEffect(() => {
    const node = sentinel.current
    if (!node || !hasNextPage) return
    const observer = new IntersectionObserver(
      (entries) => {
        if (entries[0]?.isIntersecting && !isFetchingNextPage) void fetchNextPage()
      },
      { rootMargin: "600px 0px" }
    )
    observer.observe(node)
    return () => observer.disconnect()
  }, [hasNextPage, isFetchingNextPage, fetchNextPage])

  const { t } = useI18n()
  const items = results.data?.pages.flatMap((p) => p.items) ?? []
  const filtered = Boolean(q || categoryId || deals || when !== "upcoming" || sort !== "soonest")
  const whenFilterItems = getWhenFilters()

  return (
    <section id="browse" aria-label={t("catalog.allEvents")} className="scroll-mt-24">
      <div className="mb-6 flex flex-col gap-4 border-b-2 border-border-strong pb-6">
        <div className="flex flex-wrap items-end justify-between gap-4">
          <h2 className="text-display text-4xl uppercase sm:text-5xl">{t("catalog.allEvents")}</h2>
          <div className="flex gap-2">
            <Chip active={sort === "soonest"} onClick={() => update({ sort: null })}>{t("catalog.sortSoonest")}</Chip>
            <Chip active={sort === "newest"} onClick={() => update({ sort: "newest" })}>{t("catalog.sortNewest")}</Chip>
          </div>
        </div>

        <label className="relative block">
          <span className="sr-only">{t("landing.searchLabel")}</span>
          <Search className="pointer-events-none absolute top-1/2 left-4 size-5 -translate-y-1/2 text-muted-foreground" />
          <input
            value={term}
            onChange={(e) => setTerm(e.target.value)}
            placeholder={t("catalog.searchPlaceholder")}
            className="h-14 w-full rounded-lg border-2 border-border-strong bg-card pr-12 pl-12 text-lg font-medium outline-none placeholder:text-muted-foreground focus-visible:ring-4 focus-visible:ring-ring/40"
          />
          {term && (
            <button type="button" aria-label={t("common.clear")} onClick={() => setTerm("")} className="absolute top-1/2 right-3 -translate-y-1/2 rounded-full p-1.5 hover:bg-muted">
              <X className="size-4" />
            </button>
          )}
        </label>

        <div className="-mx-4 flex gap-2 overflow-x-auto px-4 pb-1 sm:mx-0 sm:flex-wrap sm:px-0">
          {whenFilterItems.map((f) => (
            <Chip key={f.value} active={when === f.value} onClick={() => update({ when: f.value === "upcoming" ? null : f.value })}>
              {f.label}
            </Chip>
          ))}
          <span className="mx-1 w-px shrink-0 bg-border" aria-hidden />
          <Chip active={deals} onClick={() => update({ deals: deals ? null : "1" })}>
            <Percent className="size-3.5" /> {t("catalog.dealsOnly")}
          </Chip>
          {categories.data
            ?.filter((c) => !c.isArchived)
            .map((c) => (
              <Chip key={c.id} active={categoryId === c.id} onClick={() => update({ category: categoryId === c.id ? null : c.id })}>
                {c.name}
              </Chip>
            ))}
        </div>
      </div>

      {results.isError ? (
        <ErrorState error={results.error} onRetry={() => void results.refetch()} />
      ) : results.isPending ? (
        <div className="grid grid-cols-1 gap-5 sm:grid-cols-2 lg:grid-cols-3 xl:grid-cols-4">
          <CardSkeletons />
        </div>
      ) : items.length === 0 ? (
        <div className="space-y-4 text-center">
          <EmptyState
            icon={<CalendarX2 className="size-6" />}
            title={t("catalog.noEventsTitle")}
            description={t("catalog.noEventsDesc")}
          />
          {filtered && (
            <Button variant="outline" onClick={() => setParams({}, { replace: true })}>
              {t("catalog.clearFilters")}
            </Button>
          )}
        </div>
      ) : (
        <>
          <div className="grid grid-cols-1 gap-5 sm:grid-cols-2 lg:grid-cols-3 xl:grid-cols-4">
            {items.map((event, i) => (
              <EventCard key={event.id} event={event} index={i % 12} />
            ))}
            {isFetchingNextPage && <CardSkeletons count={4} />}
          </div>
          <div ref={sentinel} aria-hidden className="h-px" />
          {!hasNextPage && items.length > 12 && (
            <p className="mt-10 text-center font-mono text-xs tracking-widest text-muted-foreground uppercase">{t("catalog.eventsFound", { count: items.length })}</p>
          )}
        </>
      )}
    </section>
  )
}

export function CatalogPage() {
  const { t } = useI18n()
  const [params] = useSearchParams()
  const browsing = ["q", "category", "deals", "sort", "when"].some((key) => params.has(key))

  return (
    <div className="space-y-16">
      <header className="animate-rise">
        <p className="label-micro">{t("catalog.eyebrow")}</p>
        <h1 className="text-mega mt-2 uppercase">{t("catalog.whatsOn")}</h1>
      </header>
      {!browsing && <Rails />}
      <Browse />
    </div>
  )
}
