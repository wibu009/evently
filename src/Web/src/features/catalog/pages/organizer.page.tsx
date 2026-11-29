import { useParams } from "react-router"
import { useInfiniteQuery, useQuery } from "@tanstack/react-query"
import { BadgeCheck, CalendarX2, Ticket } from "lucide-react"

import { eventsApi } from "../api"
import { EventCard } from "../event-card"
import { EmptyState, ErrorState, LoadingState } from "@/shared/components/states"
import { Button } from "@/shared/ui/button"

/** A seller's public page: who they are and everything they have on sale. */
export function OrganizerPage() {
  const { slug = "" } = useParams()

  const organizer = useQuery({
    queryKey: ["organizer", slug],
    queryFn: ({ signal }) => eventsApi.organizer(slug, signal),
    enabled: slug.length > 0,
    staleTime: 60_000
  })

  const events = useInfiniteQuery({
    queryKey: ["browse", { organizer: slug }],
    queryFn: ({ pageParam, signal }) => eventsApi.browse({ organizer: slug, cursor: pageParam, limit: 24 }, signal),
    initialPageParam: null as string | null,
    getNextPageParam: (last) => last.nextCursor,
    enabled: slug.length > 0
  })

  if (organizer.isPending) return <LoadingState rows={3} />
  if (organizer.isError) return <ErrorState error={organizer.error} onRetry={() => void organizer.refetch()} />

  const profile = organizer.data
  const items = events.data?.pages.flatMap((p) => p.items) ?? []

  return (
    <div className="space-y-12">
      <header className="animate-rise relative overflow-hidden rounded-lg border-2 border-border-strong bg-ink p-8 text-paper shadow-hard sm:p-12">
        <div className="dot-grid absolute inset-0 opacity-20" aria-hidden />
        <p className="relative font-mono text-xs tracking-[0.3em] text-volt uppercase">Organizer</p>
        <h1 className="text-mega relative mt-3 flex flex-wrap items-center gap-4 uppercase">
          {profile.name}
          {profile.verified && <BadgeCheck className="size-12 text-sky" aria-label="Verified by Evently" />}
        </h1>
        {profile.description && <p className="relative mt-5 max-w-2xl text-lg text-paper/80">{profile.description}</p>}
        <dl className="relative mt-8 flex flex-wrap gap-8 font-mono text-sm">
          <div>
            <dt className="text-paper/50 uppercase">On sale</dt>
            <dd className="text-3xl font-bold">{profile.upcomingEvents}</dd>
          </div>
          <div>
            <dt className="text-paper/50 uppercase">Tickets sold</dt>
            <dd className="text-3xl font-bold">{Number(profile.ticketsSold).toLocaleString()}</dd>
          </div>
        </dl>
      </header>

      <section aria-label={`Events by ${profile.name}`}>
        <h2 className="text-display mb-6 flex items-center gap-3 text-4xl uppercase">
          <Ticket className="size-7" /> Upcoming
        </h2>
        {events.isPending ? (
          <LoadingState rows={3} />
        ) : items.length === 0 ? (
          <EmptyState icon={<CalendarX2 className="size-6" />} title="Nothing on sale right now" description="Check back soon — new dates get announced here first." />
        ) : (
          <>
            <div className="grid grid-cols-1 gap-5 sm:grid-cols-2 lg:grid-cols-3 xl:grid-cols-4">
              {items.map((event, i) => (
                <EventCard key={event.id} event={event} index={i} />
              ))}
            </div>
            {events.hasNextPage && (
              <div className="mt-8 text-center">
                <Button variant="outline" disabled={events.isFetchingNextPage} onClick={() => void events.fetchNextPage()}>
                  {events.isFetchingNextPage ? "Loading…" : "Show more"}
                </Button>
              </div>
            )}
          </>
        )}
      </section>
    </div>
  )
}
