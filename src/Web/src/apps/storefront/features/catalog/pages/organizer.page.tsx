import { Link, useParams } from "react-router"
import { useInfiniteQuery, useQuery } from "@tanstack/react-query"
import { ArrowUpRight, BadgeCheck, CalendarX2, Globe, MapPin, Ticket } from "lucide-react"

import { eventsApi } from "../api"
import { dateParts, venueOf } from "@/shared/events"
import { EventCard, EventLineupRow } from "../event-card"
import {
  eventDisplayClass,
  OrnamentCorners,
  OrnamentDivider,
  pageHeadlineClass,
  pageSurfaceClasses,
  pageThemeStyle,
  TextureOverlay
} from "@/shared/events"
import type { EventCardData, OrganizerProfile } from "@/shared/events"
import { EventPoster } from "@/shared/brand/poster"
import { EmptyState, ErrorState, LoadingState } from "@/shared/components/states"
import { Button } from "@/shared/ui/button"
import { useI18n } from "@/shared/i18n"
import { formatMoney } from "@/shared/lib/format"
import { safeHttpUrl } from "@/shared/lib/safe-url"
import { useTheme } from "@/shared/theme"
import { cn } from "@/shared/lib/utils"

/** `onPhoto`: the hero is a dark photo in both themes, so the text cannot use the page palette. */
function OrganizerMeta({ profile, onPhoto = false }: { profile: OrganizerProfile; onPhoto?: boolean }) {
  const { t, meta } = useI18n()
  const safeWebsite = safeHttpUrl(profile.websiteUrl)
  const surfaces = pageSurfaceClasses(profile.surfaceStyle, profile.cornerStyle)

  return (
    <div className="space-y-4">
      <div className={cn("flex flex-wrap items-center gap-3 text-sm", onPhoto ? "text-paper/85" : "text-muted-foreground")}>
        {profile.location && (
          <span className="inline-flex items-center gap-1.5">
            <MapPin className="size-4 text-[var(--page-accent,var(--flare))]" />
            {profile.location}
          </span>
        )}
        {safeWebsite && (
          <a
            href={safeWebsite}
            target="_blank"
            rel="noopener noreferrer"
            className={cn(
              surfaces.pill,
              "inline-flex items-center gap-1.5",
              onPhoto ? "text-paper hover:bg-paper/15" : "text-foreground hover:bg-muted"
            )}
          >
            <Globe className="size-3.5 text-[var(--page-accent,var(--flare))]" />
            {t("organizer.website")}
            <ArrowUpRight className="size-3.5" />
          </a>
        )}
      </div>

      <dl className={cn("inline-grid grid-cols-2 gap-px overflow-hidden bg-border text-card-foreground", surfaces.card)}>
        <div className="bg-card px-5 py-3.5">
          <dt className="label-micro">{t("organizer.onSale")}</dt>
          <dd className="mt-1 font-display text-3xl font-extrabold tabular-nums">{profile.upcomingEvents}</dd>
        </div>
        <div className="bg-card px-5 py-3.5">
          <dt className="label-micro">{t("organizer.ticketsSold")}</dt>
          <dd className="mt-1 font-display text-3xl font-extrabold tabular-nums">{Number(profile.ticketsSold).toLocaleString(meta.intlLocale)}</dd>
        </div>
      </dl>
    </div>
  )
}

function OrganizerCrest({ profile, className }: { profile: OrganizerProfile; className?: string }) {
  const { t } = useI18n()
  const safeLogo = safeHttpUrl(profile.logoUrl)
  if (safeLogo) {
    return (
      <img
        src={safeLogo}
        alt={t("organizer.crest", { name: profile.name })}
        className={cn("size-16 shrink-0 rounded-xl border-2 border-border-strong object-cover sm:size-20", className)}
      />
    )
  }

  return (
    <span
      aria-hidden
      className={cn(
        "flex size-16 shrink-0 items-center justify-center rounded-xl border-2 border-border-strong bg-[var(--page-accent,var(--volt))] font-display text-2xl font-extrabold text-[var(--page-accent-fg,var(--volt-ink))] sm:size-20",
        className
      )}
    >
      {profile.name.slice(0, 2).toUpperCase()}
    </span>
  )
}

function OrganizerHero({ profile }: { profile: OrganizerProfile }) {
  const { t } = useI18n()
  const safeBanner = safeHttpUrl(profile.heroBannerUrl)
  const surfaces = pageSurfaceClasses(profile.surfaceStyle, profile.cornerStyle)
  const headlineCase = pageHeadlineClass(profile.headlineStyle)

  const titleNode = (centered = false) => (
    <div className={cn(centered && "text-center")}>
      <p className={cn("label-micro flex items-center gap-2", centered && "justify-center")}>
        <span>{t("organizer.organizer")}</span>
        {profile.verified && (
          <span className="inline-flex items-center gap-1 text-sky">
            <BadgeCheck className="size-3.5" aria-hidden /> {t("organizer.verified")}
          </span>
        )}
      </p>
      <h1 className={cn(eventDisplayClass, headlineCase, "mt-3 text-[clamp(2.35rem,8vw,5.75rem)] hyphens-auto [overflow-wrap:break-word]")}>
        {profile.name}
      </h1>
      {profile.tagline && (
        <p className={cn("mt-4 max-w-2xl text-xl font-medium text-balance text-muted-foreground sm:text-2xl", centered && "mx-auto")}>
          {profile.tagline}
        </p>
      )}
      {profile.description && (
        <p className={cn("mt-4 max-w-2xl text-base leading-relaxed text-muted-foreground", centered && "mx-auto")}>{profile.description}</p>
      )}
    </div>
  )

  const bannerVisual = safeBanner ? (
    <img src={safeBanner} alt="" className="h-full w-full object-cover" />
  ) : (
    <div
      aria-hidden
      className="h-full w-full"
      style={{
        background:
          "radial-gradient(circle at 25% 25%, color-mix(in oklch, var(--page-accent, var(--volt)) 45%, transparent), transparent 65%), linear-gradient(135deg, var(--card), var(--muted))"
      }}
    />
  )

  switch (profile.layout) {
    case "Cinematic":
      return (
        <section className="relative isolate -mt-px min-h-[58svh] overflow-hidden border-b-2 border-border-strong bg-ink text-paper">
          <div className="absolute inset-0 -z-10">{bannerVisual}</div>
          <div className="absolute inset-0 -z-10 bg-gradient-to-t from-black/90 via-black/45 to-black/15" aria-hidden />
          <OrnamentCorners ornament={profile.ornamentStyle} />
          <div className="mx-auto flex min-h-[58svh] max-w-7xl flex-col justify-end gap-6 px-4 pt-20 pb-12 sm:px-8">
            <div className="flex flex-wrap items-end gap-5">
              <OrganizerCrest profile={profile} />
              <div className="min-w-0 flex-1">
                <p className="font-mono text-xs tracking-[0.26em] text-paper/85 uppercase">{t("organizer.organizer")}</p>
                <h1 className={cn(eventDisplayClass, headlineCase, "mt-2 flex flex-wrap items-center gap-3 text-[clamp(2.4rem,9vw,6.25rem)]")}>
                  {profile.name}
                  {profile.verified && <BadgeCheck className="size-9 text-sky" aria-label={t("organizer.verifiedAria")} />}
                </h1>
              </div>
            </div>
            {profile.tagline && <p className="max-w-2xl text-xl text-paper/85">{profile.tagline}</p>}
            {profile.description && <p className="max-w-2xl text-sm leading-relaxed text-paper/75">{profile.description}</p>}
            <OrganizerMeta profile={profile} onPhoto />
          </div>
        </section>
      )
    case "Classical":
      return (
        <section className="mx-auto max-w-5xl px-4 pt-10 sm:px-8">
          <div className={cn("relative overflow-hidden p-8 text-center sm:p-14", surfaces.card)}>
            <OrnamentCorners ornament={profile.ornamentStyle} />
            <div className="flex justify-center">
              <OrganizerCrest profile={profile} className={profile.cornerStyle === "Arch" ? "rounded-full" : undefined} />
            </div>
            <div className="mt-6">{titleNode(true)}</div>
            <OrnamentDivider ornament={profile.ornamentStyle} className="mx-auto max-w-sm" />
            {safeBanner && (
              <div className={cn("mx-auto mb-8 aspect-[21/9] max-w-3xl overflow-hidden", surfaces.heroFrame)}>{bannerVisual}</div>
            )}
            <div className="flex justify-center">
              <OrganizerMeta profile={profile} />
            </div>
          </div>
        </section>
      )
    case "Editorial":
      return (
        <section className="mx-auto max-w-7xl px-4 pt-10 sm:px-8">
          <div className="flex flex-wrap items-start gap-6">
            <OrganizerCrest profile={profile} />
            <div className="min-w-0 flex-1">{titleNode(false)}</div>
          </div>
          {safeBanner && (
            <div className={cn("relative mt-8 aspect-[21/8] overflow-hidden", surfaces.heroFrame)}>
              {bannerVisual}
              <OrnamentCorners ornament={profile.ornamentStyle} />
            </div>
          )}
          <div className="mt-8">
            <OrganizerMeta profile={profile} />
          </div>
        </section>
      )
    case "Split":
      return (
        <section className="relative grid border-b-2 border-border-strong lg:min-h-[56svh] lg:grid-cols-2">
          <div className="relative flex flex-col justify-between gap-8 px-4 py-12 sm:px-8 lg:px-12">
            <OrnamentCorners ornament={profile.ornamentStyle} />
            <div className="space-y-6">
              <OrganizerCrest profile={profile} />
              {titleNode(false)}
            </div>
            <OrganizerMeta profile={profile} />
          </div>
          <div className="relative min-h-[20rem] border-t-2 border-border-strong lg:border-t-0 lg:border-l-2">{bannerVisual}</div>
        </section>
      )
    case "Gallery":
      return (
        <section className="mx-auto max-w-7xl px-4 pt-10 sm:px-8">
          <div className="grid items-center gap-10 lg:grid-cols-[1.15fr_1fr]">
            <div className="min-w-0 space-y-6">
              <OrganizerCrest profile={profile} />
              {titleNode(false)}
              <OrnamentDivider ornament={profile.ornamentStyle} />
              <OrganizerMeta profile={profile} />
            </div>
            <div className={cn("relative aspect-[4/3] overflow-hidden", surfaces.heroFrame)}>
              {bannerVisual}
              <OrnamentCorners ornament={profile.ornamentStyle} />
            </div>
          </div>
        </section>
      )
    case "Brutalist":
      return (
        <section className="mx-auto max-w-7xl px-4 pt-8 sm:px-8">
          <div className="relative border-[3px] border-border-strong bg-card shadow-[8px_8px_0_0_var(--border-strong)]">
            <OrnamentCorners ornament={profile.ornamentStyle} />
            <div className="grid border-b-[3px] border-border-strong font-mono text-xs font-bold tracking-widest uppercase sm:grid-cols-3">
              <div className="border-b-2 border-border-strong px-4 py-2.5 sm:border-r-[3px] sm:border-b-0">/{profile.slug}</div>
              <div className="border-b-2 border-border-strong px-4 py-2.5 sm:border-r-[3px] sm:border-b-0">
                {profile.verified ? t("catalog.verifiedOrganizer") : t("organizer.independent")}
              </div>
              <div className="truncate px-4 py-2.5">{profile.location ?? t("organizer.liveEvents")}</div>
            </div>
            <div className="grid gap-6 p-6 sm:p-10 lg:grid-cols-[1.3fr_1fr] lg:items-end">
              <div className="min-w-0 space-y-6">
                <OrganizerCrest profile={profile} className="rounded-none" />
                {titleNode(false)}
              </div>
              <div className="space-y-4">
                {safeBanner && <div className="aspect-[16/9] overflow-hidden border-[3px] border-border-strong">{bannerVisual}</div>}
                <OrganizerMeta profile={profile} />
              </div>
            </div>
          </div>
        </section>
      )
    case "Stage":
      return (
        <section className="mx-auto max-w-6xl px-4 pt-10 text-center sm:px-8">
          <div className="flex justify-center">
            <OrganizerCrest profile={profile} />
          </div>
          <div className="mt-5">{titleNode(true)}</div>
          {safeBanner && (
            <div className={cn("relative mx-auto mt-8 aspect-[21/9] max-w-5xl overflow-hidden", surfaces.heroFrame)}>
              {bannerVisual}
              <OrnamentCorners ornament={profile.ornamentStyle} />
            </div>
          )}
          <div className="mt-8 flex justify-center">
            <OrganizerMeta profile={profile} />
          </div>
        </section>
      )
    default:
      return (
        <section className="mx-auto max-w-7xl px-4 pt-8 sm:px-8">
          <header className={cn("animate-rise relative overflow-hidden p-8 sm:p-12", surfaces.card)}>
            <OrnamentCorners ornament={profile.ornamentStyle} />
            <div className="relative grid gap-8 lg:grid-cols-[1.3fr_auto] lg:items-end">
              <div className="min-w-0 space-y-5">
                <OrganizerCrest profile={profile} />
                {titleNode(false)}
              </div>
              <OrganizerMeta profile={profile} />
            </div>
          </header>
        </section>
      )
  }
}

function EditorialEventRow({ event, profile }: { event: EventCardData; profile: OrganizerProfile }) {
  const { t } = useI18n()
  const parts = dateParts(event.startAtUtc)
  const surfaces = pageSurfaceClasses(profile.surfaceStyle, profile.cornerStyle)
  const headlineCase = pageHeadlineClass(profile.headlineStyle)

  return (
    <Link
      to={`/events/${event.id}`}
      className={cn("group grid overflow-hidden transition-transform duration-300 hover:-translate-y-0.5 md:grid-cols-[18rem_1fr]", surfaces.card)}
    >
      <EventPoster
        event={{
          id: event.id,
          title: event.title,
          location: event.venue,
          startAtUtc: event.startAtUtc,
          accentColor: event.accentColor,
          coverImageUrl: event.coverUrl
        }}
        className="aspect-[16/10] border-b-2 border-border-strong md:aspect-auto md:border-r-2 md:border-b-0"
      />
      <div className="flex min-w-0 flex-col justify-between gap-4 p-6">
        <div>
          <p className="label-micro">
            {parts.weekday} {parts.day} {parts.month} · {parts.time} · {venueOf(event.venue)}
          </p>
          <h3 className={cn(eventDisplayClass, headlineCase, "mt-2 text-2xl sm:text-3xl")}>{event.title}</h3>
          {event.tagline && <p className="mt-2 text-sm text-muted-foreground">{event.tagline}</p>}
        </div>
        <div className="flex items-center justify-between gap-3 border-t border-dashed border-border pt-3">
          <span className="font-mono text-sm font-bold tabular-nums">
            {event.fromPrice === null || !event.currency
              ? t("organizer.ticketsSoon")
              : event.fromPrice === 0
                ? t("organizer.freeEntry")
                : t("organizer.fromPrice", { price: formatMoney(event.fromPrice, event.currency) })}
          </span>
          <span className={cn(surfaces.cta, "inline-flex items-center gap-1.5 px-3.5 py-1.5 text-xs font-bold")}>
            {t("organizer.viewEvent")} <ArrowUpRight className="size-3.5" />
          </span>
        </div>
      </div>
    </Link>
  )
}

/** A seller's public landing page: their custom brand identity and everything they have on sale. */
export function OrganizerPage() {
  const { t } = useI18n()
  const { slug = "" } = useParams()
  const { resolvedTheme } = useTheme()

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

  if (organizer.isPending) return <LoadingState rows={3} className="mx-auto max-w-7xl px-4 py-10" />
  if (organizer.isError)
    return (
      <div className="mx-auto max-w-7xl px-4 py-10">
        <ErrorState error={organizer.error} onRetry={() => void organizer.refetch()} />
      </div>
    )

  const profile = organizer.data
  const items = events.data?.pages.flatMap((p) => p.items) ?? []
  const surfaces = pageSurfaceClasses(profile.surfaceStyle, profile.cornerStyle)
  const headlineCase = pageHeadlineClass(profile.headlineStyle)

  return (
    <div
      style={pageThemeStyle(profile, resolvedTheme)}
      className="relative isolate min-h-[75svh] overflow-x-clip bg-background pb-16 text-foreground [font-family:var(--font-body,var(--font-sans))]"
    >
      <TextureOverlay texture={profile.texture} className="-z-10" />

      <OrganizerHero profile={profile} />

      <section aria-label={t("organizer.eventsBy", { name: profile.name })} className="mx-auto mt-14 max-w-7xl px-4 sm:px-8">
        <div className="mb-6 flex flex-wrap items-end justify-between gap-4 border-b-2 border-border-strong pb-4">
          <h2 className={cn(eventDisplayClass, headlineCase, "flex items-center gap-3 text-3xl sm:text-4xl")}>
            <Ticket className="size-7 text-[var(--page-accent,var(--flare))]" /> {t("organizer.upcoming")}
          </h2>
          <span className="font-mono text-xs tracking-wider text-muted-foreground uppercase">
            {items.length} {items.length === 1 ? t("organizer.eventSingular") : t("organizer.eventPlural")}
          </span>
        </div>

        {events.isPending ? (
          <LoadingState rows={3} />
        ) : items.length === 0 ? (
          <EmptyState icon={<CalendarX2 className="size-6" />} title={t("organizer.nothingOnSale")} description={t("organizer.nothingOnSaleDesc")} />
        ) : (
          <>
            {profile.eventListStyle === "Lineup" ? (
              <div className={cn("overflow-hidden px-4 py-2 sm:px-6", surfaces.card)}>
                {items.map((event, i) => (
                  <EventLineupRow key={event.id} event={event} index={i} />
                ))}
              </div>
            ) : profile.eventListStyle === "Editorial" ? (
              <div className="space-y-5">
                {items.map((event) => (
                  <EditorialEventRow key={event.id} event={event} profile={profile} />
                ))}
              </div>
            ) : (
              <div className="grid grid-cols-1 gap-5 sm:grid-cols-2 lg:grid-cols-3 xl:grid-cols-4">
                {items.map((event, i) => (
                  <EventCard key={event.id} event={event} index={i} />
                ))}
              </div>
            )}

            {events.hasNextPage && (
              <div className="mt-8 text-center">
                <Button variant="outline" disabled={events.isFetchingNextPage} onClick={() => void events.fetchNextPage()}>
                  {events.isFetchingNextPage ? t("catalog.loadingMore") : t("organizer.showMore")}
                </Button>
              </div>
            )}
          </>
        )}
      </section>
    </div>
  )
}
