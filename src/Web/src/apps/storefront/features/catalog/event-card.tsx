import { useRef } from "react"
import { Link } from "react-router"
import { ArrowLeft, ArrowRight, ArrowUpRight, BadgeCheck, Flame, MapPin } from "lucide-react"

import { toSummary, type EventCardData, type EventSummary } from "@/shared/events"
import { DateBlock } from "@/shared/brand/date-block"
import { EventPoster } from "@/shared/brand/poster"
import { dateParts, venueOf, whenLabel } from "@/shared/events"
import { useI18n } from "@/shared/i18n"
import { formatMoney } from "@/shared/lib/format"
import { cn } from "@/shared/lib/utils"

function discountPercent(card: EventCardData): number | null {
  if (!card.compareAtPrice || card.fromPrice === null || card.compareAtPrice <= card.fromPrice) return null
  return Math.round((1 - card.fromPrice / card.compareAtPrice) * 100)
}

/** The sticker in the poster corner: the single most useful fact about this event right now. */
function Sticker({ card }: { card: EventCardData }) {
  const { t } = useI18n()
  const off = discountPercent(card)
  const base = "absolute right-4 -bottom-3 z-10 rounded-full border-2 border-ink px-2.5 py-0.5 font-mono text-[10px] font-bold tracking-[0.14em] uppercase transition-transform"

  if (card.soldOut) return <span className={cn(base, "-rotate-2 bg-ink text-paper")}>{t("catalog.soldOut")}</span>
  if (card.sellingFast) return <span className={cn(base, "rotate-2 bg-flare text-ink group-hover:-rotate-3")}><Flame className="mr-0.5 inline size-3" />{t("catalog.goingFast")}</span>
  if (off) return <span className={cn(base, "rotate-2 bg-sky text-ink group-hover:-rotate-3")}>−{off}%</span>

  return <span className={cn(base, "rotate-2 bg-volt text-volt-ink group-hover:-rotate-3")}>{whenLabel(card.startAtUtc)}</span>
}

/** Storefront card: poster on top, ticket stub underneath. Everything it shows comes from one API row. */
export function EventCard({ event, index = 0, className }: { event: EventCardData; index?: number; className?: string }) {
  const { t } = useI18n()
  const parts = dateParts(event.startAtUtc)

  return (
    <Link
      to={`/events/${event.id}`}
      className={cn("group animate-rise block rounded-lg focus-visible:outline-offset-4", className)}
      style={{ animationDelay: `${Math.min(index, 8) * 55}ms` }}
      aria-label={`${event.title}, ${parts.weekday} ${parts.day} ${parts.month}, ${event.venue}`}
    >
      <article className="lift relative flex h-full flex-col overflow-hidden rounded-lg border-2 border-border-strong bg-card">
        <div className="relative">
          <EventPoster event={toSummary(event)} className="aspect-[4/3] border-b-2 border-border-strong" />
          <Sticker card={event} />
        </div>

        <div className="relative flex flex-1 flex-col gap-3 p-4">
          <div className="flex items-start gap-3.5">
            <DateBlock utc={event.startAtUtc} />
            <div className="min-w-0 flex-1">
              <h3 className="line-clamp-2 font-display text-lg leading-tight font-extrabold tracking-tight">{event.title}</h3>
              <p className="mt-1 flex items-center gap-1 truncate text-[13px] text-muted-foreground">
                <MapPin className="size-3.5 shrink-0" />
                {venueOf(event.venue)}
              </p>
            </div>
          </div>

          <div className="mt-auto flex items-end justify-between gap-2 border-t-2 border-dashed border-border pt-3">
            <div className="min-w-0">
              <p className="flex items-center gap-1 truncate text-xs text-muted-foreground">
                {event.organizerName}
                {event.organizerVerified && <BadgeCheck className="size-3.5 shrink-0 text-sky" aria-label={t("catalog.verifiedOrganizer")} />}
              </p>
              {event.fromPrice !== null && event.currency ? (
                <p className="font-mono text-sm font-bold tabular-nums">
                  {event.fromPrice === 0 ? t("common.free") : t("catalog.fromPrice", { price: formatMoney(event.fromPrice, event.currency) })}
                  {event.compareAtPrice && event.compareAtPrice > (event.fromPrice ?? 0) && (
                    <s className="ml-1.5 font-normal text-muted-foreground">{formatMoney(event.compareAtPrice, event.currency)}</s>
                  )}
                </p>
              ) : (
                <p className="font-mono text-xs text-muted-foreground uppercase">{t("catalog.ticketsSoon")}</p>
              )}
            </div>
            <span className="flex size-9 shrink-0 items-center justify-center rounded-full border-2 border-border-strong transition-all duration-300 group-hover:rotate-45 group-hover:bg-volt group-hover:text-volt-ink">
              <ArrowUpRight className="size-4" />
            </span>
          </div>
        </div>
      </article>
    </Link>
  )
}

/** Dense "lineup" row — the way a festival poster lists its acts. */
export function EventLineupRow({ event, index }: { event: EventCardData | EventSummary; index: number }) {
  const parts = dateParts(event.startAtUtc)
  const venue = "venue" in event ? event.venue : event.location

  return (
    <Link
      to={`/events/${event.id}`}
      className="group grid grid-cols-[3.25rem_1fr_auto] items-center gap-4 border-b-2 border-border py-4 transition-colors last:border-b-0 hover:bg-volt hover:text-volt-ink sm:grid-cols-[4.5rem_1fr_10rem_auto] sm:px-3"
    >
      <span className="font-mono text-xs leading-tight font-semibold tracking-wider">
        {parts.day} {parts.month}
        <span className="block text-muted-foreground group-hover:text-volt-ink/70">{parts.weekday}</span>
      </span>
      <span className="min-w-0">
        <span className="block truncate font-display text-xl font-extrabold tracking-tight uppercase sm:text-2xl">
          <span className="mr-2 font-mono text-xs text-muted-foreground group-hover:text-volt-ink/60">{String(index + 1).padStart(2, "0")}</span>
          {event.title}
        </span>
      </span>
      <span className="hidden truncate text-sm text-muted-foreground group-hover:text-volt-ink/80 sm:block">{venueOf(venue)}</span>
      <ArrowUpRight className="size-5 transition-transform duration-300 group-hover:rotate-45" />
    </Link>
  )
}

/** A horizontally scrolling rail of cards with snap points and keyboard-reachable arrows. */
export function EventRail({
  title,
  subtitle,
  events,
  accent = "volt",
  seeAllHref
}: {
  title: string
  subtitle: string
  events: EventCardData[]
  accent?: "volt" | "flare" | "sky"
  seeAllHref?: string
}) {
  const { t } = useI18n()
  const scroller = useRef<HTMLDivElement>(null)
  const scrollBy = (direction: 1 | -1) =>
    scroller.current?.scrollBy({ left: direction * scroller.current.clientWidth * 0.85, behavior: "smooth" })

  return (
    <section aria-label={title} className="animate-rise">
      <div className="mb-4 flex items-end justify-between gap-4">
        <div className="min-w-0">
          <h2 className="text-display flex items-center gap-3 text-3xl uppercase sm:text-4xl">
            <span
              aria-hidden
              className={cn("inline-block size-3 rounded-full border-2 border-ink", accent === "volt" ? "bg-volt" : accent === "flare" ? "bg-flare" : "bg-sky")}
            />
            {title}
          </h2>
          <p className="mt-1 text-sm text-muted-foreground">
            {subtitle}
            {seeAllHref && (
              <Link to={seeAllHref} className="ml-2 font-mono text-xs font-semibold tracking-wider whitespace-nowrap uppercase underline underline-offset-4 sm:hidden">
                {t("catalog.seeAll")}
              </Link>
            )}
          </p>
        </div>
        {/* Phones swipe the rail; the arrows only pushed the header off-screen there. */}
        <div className="hidden shrink-0 items-center gap-2 sm:flex">
          {seeAllHref && (
            <Link to={seeAllHref} className="font-mono text-xs font-semibold tracking-wider uppercase underline-offset-4 hover:underline">
              {t("catalog.seeAll")}
            </Link>
          )}
          <button type="button" aria-label={t("catalog.scrollBack", { title })} onClick={() => scrollBy(-1)} className="press flex size-9 items-center justify-center rounded-full border-2 border-border-strong">
            <ArrowLeft className="size-4" />
          </button>
          <button type="button" aria-label={t("catalog.scrollForward", { title })} onClick={() => scrollBy(1)} className="press flex size-9 items-center justify-center rounded-full border-2 border-border-strong">
            <ArrowRight className="size-4" />
          </button>
        </div>
      </div>
      <div
        ref={scroller}
        className="-mx-4 flex snap-x snap-mandatory gap-4 overflow-x-auto scroll-smooth px-4 pb-4 [scrollbar-width:none] sm:-mx-0 sm:px-0 [&::-webkit-scrollbar]:hidden"
      >
        {events.map((event, i) => (
          <EventCard key={event.id} event={event} index={i} className="w-[78vw] shrink-0 snap-start sm:w-72" />
        ))}
      </div>
    </section>
  )
}
