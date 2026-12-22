import { useState } from "react"
import { Link, useNavigate } from "react-router"
import { useQuery } from "@tanstack/react-query"
import { ArrowRight, ArrowUpRight, BellRing, QrCode, ScanLine, Search, ShieldCheck, Timer, Wallet } from "lucide-react"

import { categoriesApi, cityOf, dateParts, EventCard, EventLineupRow, eventsApi, paletteFor, toSummary, venueOf } from "@/apps/storefront/features/catalog"
import type { EventCardData, EventSummary } from "@/apps/storefront/features/catalog"
import { EventPoster } from "@/shared/brand/poster"
import { Marquee, Star } from "@/shared/brand/marquee"
import { Button } from "@/shared/ui/button"
import { Skeleton } from "@/shared/ui/skeleton"
import { useAuthContext } from "@/shared/auth"
import { useI18n } from "@/shared/i18n"
import { cn } from "@/shared/lib/utils"
/** The landing page shows the same curated rails as Discover (one cached request). */
function useUpcoming() {
  return useQuery({
    queryKey: ["discover"],
    queryFn: ({ signal }) => eventsApi.discover(signal),
    staleTime: 60_000,
    select: (data) => {
      const seen = new Set<string>()
      const cards: EventCardData[] = []
      for (const key of ["hot", "soon", "new", "weekend", "deals", "selling-fast"]) {
        for (const card of data.rails.find((r) => r.key === key)?.events ?? []) {
          if (!seen.has(card.id)) {
            seen.add(card.id)
            cards.push(card)
          }
        }
      }
      return cards
    }
  })
}

function FannedTickets({ events }: { events: EventSummary[] }) {
  const { t } = useI18n()
  const picks = events.slice(0, 3)

  if (picks.length === 0) {
    return <Skeleton className="mx-auto aspect-[3/4] w-72 rotate-3 rounded-lg" />
  }

  const transforms = ["rotate-[-9deg] -translate-x-14 translate-y-6", "rotate-[7deg] translate-x-16 translate-y-2", "rotate-[-1.5deg] -translate-y-4"]

  return (
    <div className="relative mx-auto h-[27rem] w-full max-w-md">
      {picks.map((event, i) => {
        const parts = dateParts(event.startAtUtc)
        return (
          <Link
            key={event.id}
            to={`/events/${event.id}`}
            className={cn(
              "group animate-rise absolute top-0 left-1/2 w-64 -ml-32 transition-transform duration-500 ease-[var(--ease-out)] hover:z-30 hover:!rotate-0 hover:!-translate-y-6 sm:w-72 sm:-ml-36",
              transforms[i],
              i === 2 && "z-20"
            )}
            style={{ animationDelay: `${200 + i * 120}ms` }}
          >
            <div className="overflow-hidden rounded-lg border-2 border-ink bg-paper text-ink shadow-[6px_6px_0_0_var(--ink)]">
              <EventPoster event={event} className="aspect-[4/3.6] border-b-2 border-ink" />
              <div className="flex items-stretch">
                <div className="min-w-0 flex-1 p-3.5">
                  <p className="font-mono text-[9px] font-semibold tracking-[0.2em] text-ink/60 uppercase">{t("landing.admitOne")}</p>
                  <p className="mt-0.5 truncate font-display text-[15px] font-extrabold tracking-tight">{event.title}</p>
                  <p className="truncate font-mono text-[10px] text-ink/60">{venueOf(event.location)}</p>
                </div>
                <div className="w-[2px] bg-[linear-gradient(to_bottom,var(--ink)_55%,transparent_0)] bg-[length:2px_8px]" />
                <div className="flex w-16 flex-col items-center justify-center bg-volt">
                  <span className="font-mono text-[9px] font-bold tracking-widest">{parts.month}</span>
                  <span className="font-display text-2xl leading-none font-extrabold">{parts.day}</span>
                </div>
              </div>
            </div>
          </Link>
        )
      })}
      <span className="animate-stamp absolute right-2 bottom-6 z-30 rotate-[-8deg] rounded-md border-[3px] border-flare px-3 py-1 font-display text-lg font-extrabold tracking-tight text-flare uppercase sm:right-0">
        {t("landing.onSaleNow")}
      </span>
    </div>
  )
}

function Hero({ events, total }: { events: EventSummary[]; total: number | null }) {
  const { t } = useI18n()
  const navigate = useNavigate()
  const [term, setTerm] = useState("")
  const cities = [...new Set(events.map((e) => cityOf(e.location)))].slice(0, 4)

  return (
    <section className="relative overflow-hidden border-b-2 border-border-strong">
      <div aria-hidden className="dot-grid pointer-events-none absolute inset-0 opacity-60 [mask-image:linear-gradient(to_bottom,black,transparent_85%)]" />
      <div className="relative mx-auto grid max-w-[90rem] items-center gap-12 px-4 pt-10 pb-16 sm:px-6 lg:grid-cols-[1.25fr_1fr] lg:px-10 lg:pt-16 lg:pb-24">
        <div>
          <p className="label-micro animate-rise flex flex-wrap items-center gap-x-3 gap-y-1">
            <span className="flex items-center gap-1.5 text-foreground">
              <span className="animate-blink size-2 rounded-full bg-flare" />
              {total === null ? t("landing.loadingLineup") : t("landing.eventsOnSale", { count: total })}
            </span>
            {cities.length > 0 && <span>· {cities.join(" · ")}</span>}
          </p>

          <h1 className="animate-rise mt-5 font-display text-[clamp(3.1rem,12vw,5rem)] leading-[var(--leading-mega)] font-extrabold [letter-spacing:var(--tracking-mega)] [padding-top:var(--display-top-pad)] uppercase [animation-delay:80ms] lg:text-[clamp(4rem,5.7vw,6.4rem)]">
            {t("landing.headlineLine1")}
            <br />
            {t("landing.headlineLine2")}
            <br />
            <span className="marker">{t("landing.headlineLine3Accent")}</span> <span className="text-outline">{t("landing.headlineLine3Outline")}</span>
          </h1>

          <p className="animate-rise mt-7 max-w-md text-base leading-relaxed text-muted-foreground [animation-delay:160ms] sm:text-lg">
            {t("landing.subtitle")}
          </p>

          <form
            className="animate-rise mt-8 flex max-w-xl flex-col gap-2 [animation-delay:220ms] sm:flex-row"
            onSubmit={(e) => {
              e.preventDefault()
              const q = term.trim()
              void navigate(q ? `/events?q=${encodeURIComponent(q)}` : "/events")
            }}
          >
            <label className="relative flex-1">
              <span className="sr-only">{t("landing.searchLabel")}</span>
              <Search className="absolute top-1/2 left-4 size-5 -translate-y-1/2 text-muted-foreground" />
              <input
                value={term}
                onChange={(e) => setTerm(e.target.value)}
                placeholder={t("landing.searchPlaceholder")}
                className="h-14 w-full rounded-md border-2 border-border-strong bg-card pr-4 pl-12 text-base outline-none placeholder:text-muted-foreground focus-visible:shadow-hard"
              />
            </label>
            <Button type="submit" variant="volt" size="xl">
              {t("landing.browseAll")} <ArrowRight />
            </Button>
          </form>
        </div>

        <div className="hidden sm:block">
          <FannedTickets events={events} />
        </div>
      </div>
    </section>
  )
}

function TitleTicker({ events }: { events: EventSummary[] }) {
  if (events.length === 0) return null

  return (
    <Marquee className="border-b-2 border-border-strong bg-foreground py-4 text-background" duration={55}>
      {events.map((event, i) => (
        <Link key={event.id} to={`/events/${event.id}`} className="flex items-center gap-6 px-6 hover:text-volt">
          <span className={cn("font-display text-3xl font-extrabold tracking-tight whitespace-nowrap uppercase sm:text-4xl", i % 2 === 1 && "text-outline [-webkit-text-stroke-color:var(--background)]")}>
            {event.title}
          </span>
          <Star className="size-5 text-volt" />
        </Link>
      ))}
    </Marquee>
  )
}

function SectionHeading({ index, kicker, title, action }: { index: string; kicker: string; title: React.ReactNode; action?: React.ReactNode }) {
  return (
    <div className="mb-8 flex flex-col gap-4 sm:flex-row sm:items-end sm:justify-between">
      <div>
        <p className="label-micro">
          <span className="text-flare">{index}</span> — {kicker}
        </p>
        <h2 className="text-display mt-3 text-4xl uppercase sm:text-6xl">{title}</h2>
      </div>
      {action}
    </div>
  )
}

function UpNext({ events, isPending }: { events: EventSummary[]; isPending: boolean }) {
  const { t } = useI18n()
  const [featured, ...rest] = events

  return (
    <section className="mx-auto max-w-[90rem] px-4 py-20 sm:px-6 lg:px-10">
      <SectionHeading
        index="01"
        kicker={t("landing.comingNext")}
        title={t("landing.pickYourNight")}
        action={
          <Button asChild variant="outline">
            <Link to="/events">
              {t("landing.fullCalendar")} <ArrowUpRight />
            </Link>
          </Button>
        }
      />

      {isPending ? (
        <div className="grid gap-6 lg:grid-cols-[1fr_1.3fr]">
          <Skeleton className="aspect-[4/5] rounded-lg" />
          <div className="space-y-3">
            {Array.from({ length: 6 }).map((_, i) => (
              <Skeleton key={i} className="h-14 rounded-md" />
            ))}
          </div>
        </div>
      ) : !featured ? (
        <p className="rounded-lg border-2 border-dashed p-10 text-center text-muted-foreground">{t("landing.seasonBookedEmpty")}</p>
      ) : (
        <div className="grid gap-8 lg:grid-cols-[1fr_1.3fr] lg:gap-12">
          <Link to={`/events/${featured.id}`} className="group block">
            <div className="lift overflow-hidden rounded-lg border-2 border-border-strong">
              <EventPoster event={featured} size="lg" className="aspect-[5/4]" />
            </div>
            <div className="mt-4 flex items-center justify-between gap-4">
              <div className="min-w-0">
                <p className="label-micro">{t("landing.featuredLabel")}</p>
                <p className="truncate font-display text-2xl font-extrabold tracking-tight">{featured.title}</p>
              </div>
              <span className="flex size-12 shrink-0 items-center justify-center rounded-full border-2 border-border-strong bg-volt text-volt-ink transition-transform group-hover:rotate-45">
                <ArrowUpRight className="size-5" />
              </span>
            </div>
          </Link>
          <div className="border-t-2 border-border-strong">
            {rest.slice(0, 7).map((event, i) => (
              <EventLineupRow key={event.id} event={event} index={i + 1} />
            ))}
          </div>
        </div>
      )}
    </section>
  )
}

function Scenes() {
  const { t } = useI18n()
  const categoriesQuery = useQuery({
    queryKey: ["categories"],
    queryFn: ({ signal }) => categoriesApi.list(signal),
    staleTime: 5 * 60_000
  })

  const categories = (categoriesQuery.data ?? []).filter((c) => !c.isArchived)

  if (categoriesQuery.isSuccess && categories.length === 0) return null

  return (
    <section className="border-y-2 border-border-strong bg-secondary/50">
      <div className="mx-auto max-w-[90rem] px-4 py-20 sm:px-6 lg:px-10">
        <SectionHeading index="02" kicker={t("landing.scenesKicker")} title={t("landing.scenesTitle")} />
        <div className="grid grid-cols-2 gap-3 sm:gap-4 lg:grid-cols-3">
          {categoriesQuery.isPending
            ? Array.from({ length: 6 }).map((_, i) => <Skeleton key={i} className="h-36 rounded-lg sm:h-44" />)
            : categories.map((category, i) => {
                const palette = paletteFor(category.id)
                return (
                  <Link
                    key={category.id}
                    to={`/events?category=${category.id}`}
                    className="group animate-rise relative flex h-36 flex-col justify-between overflow-hidden rounded-lg border-2 border-ink p-4 transition-transform duration-300 hover:-rotate-1 sm:h-44 sm:p-5"
                    style={{ background: palette.bg, color: palette.fg, animationDelay: `${i * 60}ms` }}
                  >
                    <span className="flex items-center justify-between font-mono text-xs font-bold tracking-widest">
                      {String(i + 1).padStart(2, "0")}
                      <ArrowUpRight className="size-5 transition-transform duration-300 group-hover:rotate-45" />
                    </span>
                    <span className="font-display text-2xl leading-[var(--leading-display)] font-extrabold tracking-tight uppercase sm:text-4xl">{category.name}</span>
                    <span aria-hidden className="absolute -right-6 -bottom-6 size-24 rounded-full border-[10px] opacity-30" style={{ borderColor: palette.accent }} />
                  </Link>
                )
              })}
        </div>
      </div>
    </section>
  )
}

function HowItWorks() {
  const { t } = useI18n()
  const steps = [
    {
      icon: Timer,
      title: t("landing.stepReserveTitle"),
      body: t("landing.stepReserveBody")
    },
    {
      icon: Wallet,
      title: t("landing.stepPayTitle"),
      body: t("landing.stepPayBody")
    },
    {
      icon: QrCode,
      title: t("landing.stepScanTitle"),
      body: t("landing.stepScanBody")
    }
  ]

  return (
    <section className="mx-auto max-w-[90rem] px-4 py-20 sm:px-6 lg:px-10">
      <SectionHeading index="03" kicker={t("landing.howKicker")} title={t("landing.howTitle")} />
      <ol className="grid gap-5 md:grid-cols-3">
        {steps.map((step, i) => (
          <li key={step.title} className="ticket-edge animate-rise relative bg-card p-6 [--notch-y:5.75rem]" style={{ animationDelay: `${i * 90}ms` }}>
            <div className="flex items-center justify-between">
              <span className="flex size-12 items-center justify-center rounded-md border-2 border-border-strong bg-volt text-volt-ink">
                <step.icon className="size-5" />
              </span>
              <span className="font-display text-6xl leading-none font-extrabold tracking-tighter text-foreground/10">{i + 1}</span>
            </div>
            <div className="perforation my-6" />
            <h3 className="font-display text-3xl font-extrabold tracking-tight uppercase">{step.title}</h3>
            <p className="mt-2 text-sm leading-relaxed text-muted-foreground">{step.body}</p>
          </li>
        ))}
      </ol>
      <div className="mt-6 grid gap-3 sm:grid-cols-3">
        {[
          { icon: ShieldCheck, text: t("landing.guaranteeRefund") },
          { icon: BellRing, text: t("landing.guaranteeWaitlist") },
          { icon: ScanLine, text: t("landing.guaranteeQr") }
        ].map((item) => (
          <p key={item.text} className="flex items-center gap-3 rounded-md border-2 border-border px-4 py-3 text-sm font-medium">
            <item.icon className="size-4 shrink-0 text-flare" />
            {item.text}
          </p>
        ))}
      </div>
    </section>
  )
}

function OrganizerBand() {
  const { t } = useI18n()

  return (
    <section className="px-4 sm:px-6 lg:px-10">
      <div className="relative mx-auto max-w-[90rem] overflow-hidden rounded-md border-2 border-ink bg-ink text-paper">
        <div aria-hidden className="absolute inset-0 opacity-30 [background-image:radial-gradient(var(--volt)_1px,transparent_1.4px)] [background-size:22px_22px] [mask-image:linear-gradient(to_left,black,transparent_70%)]" />
        <div className="relative grid gap-10 p-8 sm:p-12 lg:grid-cols-[1.3fr_1fr] lg:p-16">
          <div>
            <p className="font-mono text-xs font-semibold tracking-[0.18em] text-volt uppercase">{t("landing.organizerEyebrow")}</p>
            <h2 className="mt-4 font-display text-4xl leading-[var(--leading-display)] font-extrabold tracking-[-0.03em] uppercase sm:text-5xl">
              {t("landing.organizerHeadline")}
            </h2>
            <p className="mt-6 max-w-lg text-base leading-relaxed text-paper/70">
              {t("landing.organizerBody")}
            </p>
            <div className="mt-8 flex flex-wrap gap-3">
              <Button asChild variant="volt" size="lg">
                <Link to="/organizers">
                  {t("landing.readWhy")} <ArrowRight />
                </Link>
              </Button>
            </div>
          </div>
          <dl className="grid grid-cols-2 gap-px self-end overflow-hidden rounded-lg border-2 border-paper/20 bg-paper/20">
            {[
              ["0", t("landing.statOversoldLabel")],
              [t("landing.statHoldValue"), t("landing.statHoldLabel")],
              [t("landing.statTapValue"), t("landing.statTapLabel")],
              [t("landing.statLiveValue"), t("landing.statLiveLabel")]
            ].map(([value, label]) => (
              <div key={label} className="bg-ink p-5">
                <dt className="font-display text-4xl leading-[var(--leading-display)] font-extrabold tracking-tight text-volt">{value}</dt>
                <dd className="mt-1 text-xs leading-relaxed text-paper/60">{label}</dd>
              </div>
            ))}
          </dl>
        </div>
      </div>
    </section>
  )
}

function ClosingCta() {
  const { isAuthenticated, register } = useAuthContext()
  const { t } = useI18n()

  return (
    <section className="mx-auto max-w-[90rem] px-4 pt-24 text-center sm:px-6 lg:px-10">
      <p className="label-micro">{t("landing.onSaleNow")}</p>
      <h2 className="text-mega mx-auto mt-4 max-w-5xl uppercase">
        {t("landing.pickYourNight")}
      </h2>
      <div className="mt-10 flex flex-wrap justify-center gap-3">
        <Button asChild variant="volt" size="xl">
          <Link to="/events">
            {t("nav.browseEvents")} <ArrowRight />
          </Link>
        </Button>
        {!isAuthenticated && (
          <Button variant="outline" size="xl" onClick={() => void register("/events")}>
            {t("common.joinFree")}
          </Button>
        )}
      </div>
    </section>
  )
}

export function LandingPage() {
  const { t } = useI18n()
  const upcoming = useUpcoming()
  const cards = upcoming.data ?? []
  const events = cards.map(toSummary)

  return (
    <div>
      <Hero events={events} total={upcoming.data ? cards.length : null} />
      <TitleTicker events={events} />
      <UpNext events={events} isPending={upcoming.isPending} />
      {upcoming.isError && (
        <p className="mx-auto -mt-10 mb-10 max-w-[90rem] px-4 text-sm text-destructive sm:px-6 lg:px-10">{t("landing.lineupError")}</p>
      )}
      <Scenes />
      <HowItWorks />
      {events.length > 8 && (
        <section className="mx-auto max-w-[90rem] px-4 pb-20 sm:px-6 lg:px-10">
          <SectionHeading index="04" kicker={t("landing.moreKicker")} title={t("landing.moreTitle")} />
          <div className="grid gap-5 sm:grid-cols-2 lg:grid-cols-4">
            {cards.slice(8, 12).map((event, i) => (
              <EventCard key={event.id} event={event} index={i} />
            ))}
          </div>
        </section>
      )}
      <OrganizerBand />
      <ClosingCta />
    </div>
  )
}
