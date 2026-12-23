import { useState } from "react"
import { Link, useNavigate, useParams } from "react-router"
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { toast } from "sonner"
import {
  ArrowLeft,
  BadgeCheck,
  BellRing,
  CalendarClock,
  Check,
  Clock3,
  Flag,
  Gift,
  MapPin,
  Minus,
  Plus,
  Share2,
  ShieldAlert,
  ShieldCheck,
  Sparkles,
  Ticket,
  Timer,
  Undo2
} from "lucide-react"

import { cartApi } from "@/apps/storefront/features/cart"
import { categoriesApi, eventsApi } from "../api"
import { waitingListApi } from "@/apps/storefront/features/waiting-list"
import type { EventAvailability, EventDetail, TicketTypeResponse } from "@/shared/events"
import { useAuthContext, useSignInPrompt } from "@/shared/auth"
import { EventPoster } from "@/shared/brand/poster"
import { ErrorState, LoadingState, StatusBadge } from "@/shared/components/states"
import { Button } from "@/shared/ui/button"
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle, DialogTrigger } from "@/shared/ui/dialog"
import { Input } from "@/shared/ui/input"
import { Label } from "@/shared/ui/label"
import { Textarea } from "@/shared/ui/textarea"
import { dateParts, isUpcoming, paletteFor } from "@/shared/events"
import {
  eventDisplayClass,
  OrnamentCorners,
  OrnamentDivider,
  pageHeadlineClass,
  pageSurfaceClasses,
  pageThemeStyle,
  TextureOverlay
} from "@/shared/events"
import { ContentSections, MediaFrame, MediaGallery } from "@/shared/events"
import { VenueSection } from "../event-venue"
import { formatEventDate, formatMoney } from "@/shared/lib/format"
import { ApiError, errorMessage } from "@/shared/lib/http"
import { safeHttpUrl } from "@/shared/lib/safe-url"
import { RefundPromise } from "@/shared/components/refund-promise"
import { useI18n } from "@/shared/i18n"
import { useTheme } from "@/shared/theme"
import { isHex } from "@/shared/events"
import { eventQueryOptions } from "../lookups"
import { cn } from "@/shared/lib/utils"

function TicketStub({
  ticketType,
  event,
  available,
  index,
  onSale,
  requireAuth
}: {
  ticketType: TicketTypeResponse
  event: EventDetail
  /** Live stock; null while loading (never guessed from capacity). */
  available: number | null
  index: number
  onSale: boolean
  requireAuth: (action: () => void) => void
}) {
  const queryClient = useQueryClient()
  const navigate = useNavigate()
  const { isAuthenticated } = useAuthContext()
  const { t } = useI18n()
  const [quantity, setQuantity] = useState(1)
  const soldOut = available !== null && available <= 0
  const max = Math.max(1, Math.min(ticketType.maxPerOrder || 10, available ?? 1))
  const stripe = isHex(ticketType.color) ? ticketType.color : paletteFor(ticketType.ticketTypeId).bg
  const safeStripeImage = safeHttpUrl(ticketType.backgroundImageUrl)
  const onSaleNow = ticketType.compareAtPrice !== null && ticketType.compareAtPrice > ticketType.price
  const surfaces = pageSurfaceClasses(event.surfaceStyle, event.cornerStyle)
  const useTicketNotch = event.surfaceStyle === "Poster" || event.surfaceStyle === "Glass"

  const waitlistQuery = useQuery({
    queryKey: ["waiting-list"],
    queryFn: ({ signal }) => waitingListApi.myEntries(signal),
    enabled: isAuthenticated && soldOut
  })
  const joined = waitlistQuery.data?.some((entry) => entry.ticketTypeId === ticketType.ticketTypeId && entry.status !== "Removed")

  const refreshStock = () => void queryClient.invalidateQueries({ queryKey: ["availability", event.id] })

  const addToCart = useMutation({
    mutationFn: cartApi.addItem,
    onSuccess: () => {
      toast.success(t("eventDetail.addedToCart", { qty: quantity, name: ticketType.name }), {
        description: t("eventDetail.addedToCartDesc"),
        action: { label: t("eventDetail.viewCart"), onClick: () => void navigate("/cart") }
      })
      setQuantity(1)
      void queryClient.invalidateQueries({ queryKey: ["cart"] })
      refreshStock()
    },
    onError: (error) => {
      if (error instanceof ApiError && error.title === "Carts.DifferentOrganizer") {
        toast.error(t("eventDetail.oneOrgTitle"), {
          description: t("eventDetail.oneOrgDesc"),
          action: { label: t("eventDetail.openCart"), onClick: () => void navigate("/cart") }
        })
      } else {
        toast.error(errorMessage(error, t("eventDetail.couldNotAddToCart")))
      }
      refreshStock()
    }
  })

  const join = useMutation({
    mutationFn: waitingListApi.join,
    onSuccess: () => {
      toast.success(t("eventDetail.waitlistJoined"), { description: t("eventDetail.waitlistJoinedDesc") })
      void queryClient.invalidateQueries({ queryKey: ["waiting-list"] })
    },
    onError: (error) => toast.error(errorMessage(error, t("eventDetail.waitlistJoinFailed")))
  })

  const leave = useMutation({
    mutationFn: waitingListApi.leave,
    onSuccess: () => {
      toast.info(t("eventDetail.waitlistLeft"))
      void queryClient.invalidateQueries({ queryKey: ["waiting-list"] })
    },
    onError: (error) => toast.error(errorMessage(error, t("eventDetail.waitlistLeaveFailed")))
  })

  return (
    <article
      className={cn(
        "animate-rise relative overflow-hidden text-card-foreground",
        useTicketNotch ? "ticket-edge" : "",
        surfaces.card,
        !onSale && "opacity-70"
      )}
      style={{ animationDelay: `${index * 70}ms` }}
      aria-label={ticketType.name}
    >
      <div className="absolute inset-y-0 left-0 w-2.5 overflow-hidden" style={{ background: stripe }} aria-hidden>
        {safeStripeImage && <img src={safeStripeImage} alt="" className="h-full w-full object-cover" loading="lazy" />}
      </div>
      <div className="grid sm:grid-cols-[1fr_auto]">
        <div className="py-5 pr-5 pl-8">
          <div className="flex flex-wrap items-center gap-2">
            <h3 className="font-display text-2xl font-extrabold tracking-tight">{ticketType.name}</h3>
            {ticketType.zone && (
              <span className={surfaces.pill}>
                <MapPin className="mr-1 inline size-3" />
                {ticketType.zone}
              </span>
            )}
            {soldOut ? (
              <span className="rounded-full border-2 border-destructive px-2 py-0.5 font-mono text-[10px] font-bold tracking-widest text-destructive uppercase">
                {t("eventDetail.soldOut")}
              </span>
            ) : available !== null && available <= 20 ? (
              <span className="rounded-full border-2 border-flare bg-flare/10 px-2 py-0.5 font-mono text-[10px] font-bold tracking-widest text-flare uppercase">
                {t("eventDetail.leftCount", { count: available })}
              </span>
            ) : null}
          </div>
          {ticketType.description && <p className="mt-2 max-w-prose text-sm text-muted-foreground">{ticketType.description}</p>}
          <p className="mt-4 flex items-baseline gap-3">
            <span className="font-display text-4xl font-extrabold tracking-tighter tabular-nums">
              {ticketType.price === 0 ? t("common.free") : formatMoney(ticketType.price, ticketType.currency)}
            </span>
            {onSaleNow && (
              <>
                <s className="font-mono text-muted-foreground tabular-nums">{formatMoney(ticketType.compareAtPrice!, ticketType.currency)}</s>
                <span className="rounded-full bg-sky px-2 py-0.5 font-mono text-[10px] font-bold text-ink uppercase">
                  −{Math.round((1 - ticketType.price / ticketType.compareAtPrice!) * 100)}%
                </span>
              </>
            )}
          </p>
        </div>

        <div className="flex items-center gap-3 border-t-2 border-dashed border-border px-5 py-4 sm:border-t-0 sm:border-l-2 sm:py-5 sm:pr-6 sm:pl-6">
          {!onSale ? (
            <span className="font-mono text-xs tracking-wider text-muted-foreground uppercase">{t("eventDetail.salesClosed")}</span>
          ) : soldOut ? (
            joined ? (
              <div className="flex items-center gap-2">
                <span className="flex items-center gap-1 font-mono text-xs font-bold tracking-wider text-success uppercase">
                  <Check className="size-4" /> {t("eventDetail.queued")}
                </span>
                <Button variant="outline" size="sm" disabled={leave.isPending} onClick={() => leave.mutate(ticketType.ticketTypeId)}>
                  {t("eventDetail.leave")}
                </Button>
              </div>
            ) : (
              <Button variant="outline" disabled={join.isPending} onClick={() => requireAuth(() => join.mutate(ticketType.ticketTypeId))}>
                <BellRing /> {t("eventDetail.notifyMe")}
              </Button>
            )
          ) : (
            <>
              <div className="flex items-center rounded-md border-2 border-border-strong" role="group" aria-label={t("eventDetail.qtyGroup", { name: ticketType.name })}>
                <button
                  type="button"
                  className="flex size-9 items-center justify-center disabled:opacity-30"
                  aria-label={t("eventDetail.qtyDecrease")}
                  disabled={quantity <= 1}
                  onClick={() => setQuantity((q) => Math.max(1, q - 1))}
                >
                  <Minus className="size-4" />
                </button>
                <span key={quantity} className="animate-pop w-8 text-center font-mono font-bold tabular-nums" aria-live="polite">
                  {quantity}
                </span>
                <button
                  type="button"
                  className="flex size-9 items-center justify-center disabled:opacity-30"
                  aria-label={t("eventDetail.qtyIncrease")}
                  disabled={quantity >= max}
                  onClick={() => setQuantity((q) => Math.min(max, q + 1))}
                >
                  <Plus className="size-4" />
                </button>
              </div>
              <Button
                variant="default"
                className={cn("flex-1 sm:flex-none", surfaces.cta)}
                disabled={addToCart.isPending || available === null}
                onClick={() => requireAuth(() => addToCart.mutate({ ticketTypeId: ticketType.ticketTypeId, quantity }))}
              >
                <Ticket /> {addToCart.isPending ? t("eventDetail.adding") : t("eventDetail.add")}
              </Button>
            </>
          )}
        </div>
      </div>

      {ticketType.perks.length > 0 && (
        <ul className="grid gap-px border-t-2 border-dashed border-border bg-border sm:grid-cols-2">
          {ticketType.perks.map((perk, i) => {
            const safePerkImg = safeHttpUrl(perk.imageUrl)
            return (
              <li key={`${perk.title}-${i}`} className="flex gap-3 bg-card py-3 pr-4 pl-8">
                {safePerkImg ? (
                  <img src={safePerkImg} alt="" loading="lazy" className="size-14 shrink-0 rounded-md border-2 border-border-strong object-cover" />
                ) : (
                  <span className="flex size-14 shrink-0 items-center justify-center rounded-md border-2 border-border-strong bg-muted">
                    {perk.kind === "Gift" ? (
                      <Gift className="size-5 text-[var(--page-accent,var(--flare))]" />
                    ) : (
                      <Sparkles className="size-5 text-[var(--page-accent,var(--flare))]" />
                    )}
                  </span>
                )}
                <div className="min-w-0">
                  <p className="text-sm font-bold">
                    <span className="mr-1.5 font-mono text-[10px] tracking-widest text-muted-foreground uppercase">
                      {perk.kind === "Gift" ? t("eventDetail.gift") : t("eventDetail.perk")}
                    </span>
                    {perk.title}
                  </p>
                  {perk.detail && <p className="mt-0.5 text-xs text-muted-foreground">{perk.detail}</p>}
                </div>
              </li>
            )
          })}
        </ul>
      )}
    </article>
  )
}

function Facts({ event }: { event: EventDetail }) {
  const { t } = useI18n()
  const surfaces = pageSurfaceClasses(event.surfaceStyle, event.cornerStyle)
  return (
    <dl className={cn("grid gap-px overflow-hidden bg-border sm:grid-cols-2", surfaces.card)}>
      <div className="flex gap-3 bg-card p-4">
        <CalendarClock className="mt-0.5 size-5 shrink-0 text-[var(--page-accent,var(--flare))]" />
        <div className="min-w-0">
          <dt className="label-micro">{t("eventDetail.when")}</dt>
          <dd className="mt-1 text-sm font-semibold">{formatEventDate(event.startAtUtc, event.endAtUtc)}</dd>
        </div>
      </div>
      <a href="#venue" className="flex gap-3 bg-card p-4 transition-colors hover:bg-muted">
        <MapPin className="mt-0.5 size-5 shrink-0 text-[var(--page-accent,var(--flare))]" />
        <div className="min-w-0">
          <dt className="label-micro">{t("eventDetail.where")}</dt>
          <dd className="mt-1 text-sm font-semibold">{event.venueName ?? event.location}</dd>
        </div>
      </a>
    </dl>
  )
}

/** Rough width of the widest letter of a display face, in em. */
const letterWidth = (typeface: string) => (typeface === "AvantGarde" ? 0.9 : typeface === "Condensed" ? 0.52 : 0.76)

/** Shrinks a title with a long word until that word fits its column, so it is never cut in the middle ("PHOTOGRAPH-Y"). */
function FittedTitle({ event }: { event: EventDetail }) {
  const longest = Math.max(...event.title.split(/\s+/).map((word) => word.length))
  if (longest < 10) return event.title

  return (
    <span className="block" style={{ fontSize: `min(1em, calc(100cqi / ${(longest * letterWidth(event.typeface)).toFixed(2)}))` }}>
      {event.title}
    </span>
  )
}

function Title({ event, className, centered = false }: { event: EventDetail; className?: string; centered?: boolean }) {
  const headlineCase = pageHeadlineClass(event.headlineStyle)
  return (
    <>
      <h1 className={cn(eventDisplayClass, headlineCase, "[container-type:inline-size] hyphens-auto [overflow-wrap:break-word]", centered && "mx-auto text-center", className)}>
        <FittedTitle event={event} />
      </h1>
      {event.tagline && (
        <p className={cn("mt-4 max-w-2xl text-xl font-medium text-balance text-muted-foreground sm:text-2xl", centered && "mx-auto text-center")}>
          {event.tagline}
        </p>
      )}
    </>
  )
}

/**
 * The organizer chose one of 8 distinctive layouts (Poster, Cinematic, Editorial, Split, Classical, Gallery, Brutalist, Stage)
 * paired with SurfaceStyle, CornerStyle, OrnamentStyle, and HeadlineStyle.
 */
function Hero({ event, heroMedia }: { event: EventDetail; heroMedia: React.ReactNode }) {
  const { t } = useI18n()
  const safeBanner = safeHttpUrl(event.heroBannerUrl)
  const safeCover = safeHttpUrl(event.images.find((i) => i.kind === "Image")?.imageUrl ?? null)
  // Every hero prints the title, date and place itself: the artwork stays clean instead of repeating them on top.
  const poster = <EventPoster event={{ ...event, coverImageUrl: safeBanner ?? safeCover }} size="lg" showMeta={false} className="h-full w-full" />
  const surfaces = pageSurfaceClasses(event.surfaceStyle, event.cornerStyle)
  const headlineCase = pageHeadlineClass(event.headlineStyle)
  const parts = dateParts(event.startAtUtc)

  switch (event.layout) {
    case "Cinematic":
      return (
        <section className="relative isolate -mt-px min-h-[78svh] overflow-hidden border-b-2 border-border-strong bg-ink text-paper">
          <div className="absolute inset-0 -z-10">{heroMedia ?? poster}</div>
          <div className="absolute inset-0 -z-10 bg-gradient-to-t from-black/90 via-black/40 to-black/10" aria-hidden />
          <OrnamentCorners ornament={event.ornamentStyle} />
          <div className="mx-auto flex min-h-[78svh] max-w-7xl flex-col justify-end px-4 pt-24 pb-12 sm:px-8">
            <h1 className={cn(eventDisplayClass, headlineCase, "[container-type:inline-size] text-[clamp(2.25rem,12vw,3.75rem)] hyphens-auto [overflow-wrap:break-word] sm:text-8xl xl:text-[9rem]")}>
              <FittedTitle event={event} />
            </h1>
            {event.tagline && <p className="mt-4 max-w-2xl text-xl font-medium text-paper/80 sm:text-2xl">{event.tagline}</p>}
            <p className="mt-6 font-mono text-sm tracking-widest uppercase">
              {formatEventDate(event.startAtUtc, event.endAtUtc)} · {event.venueName ?? event.location}
            </p>
          </div>
        </section>
      )
    case "Editorial":
      return (
        <section className="mx-auto max-w-7xl px-4 pt-10 sm:px-8">
          <p className="label-micro">{t("eventDetail.presentedBy", { name: event.organizerName })}</p>
          <Title event={event} className="mt-4 text-[clamp(2.25rem,12vw,3.75rem)] sm:text-8xl xl:text-[8.5rem]" />
          <div className={cn("relative mt-10 aspect-[21/9] overflow-hidden", surfaces.heroFrame)}>
            {heroMedia ?? poster}
            <OrnamentCorners ornament={event.ornamentStyle} />
          </div>
          <div className="mt-8 max-w-3xl">
            <Facts event={event} />
          </div>
        </section>
      )
    case "Split":
      return (
        <section className="relative grid border-b-2 border-border-strong lg:min-h-[82svh] lg:grid-cols-2">
          <div className="relative flex flex-col justify-end gap-6 px-4 py-12 sm:px-8 lg:px-12">
            <OrnamentCorners ornament={event.ornamentStyle} />
            <Title event={event} className="text-[clamp(2.25rem,12vw,3.75rem)] sm:text-7xl xl:text-8xl" />
            <Facts event={event} />
          </div>
          <div className="relative min-h-[50svh] border-t-2 border-border-strong lg:border-t-0 lg:border-l-2">{heroMedia ?? poster}</div>
        </section>
      )
    case "Classical":
      return (
        <section className="mx-auto max-w-5xl px-4 pt-10 text-center sm:px-8">
          <div className={cn("relative overflow-hidden p-8 sm:p-14", surfaces.card)}>
            <OrnamentCorners ornament={event.ornamentStyle} />
            <p className="font-mono text-[11px] tracking-[0.28em] text-muted-foreground uppercase">
              {event.organizerName} · {parts.day} {parts.month}
            </p>
            <Title event={event} centered className="mt-5 text-[clamp(2.35rem,9vw,5.25rem)]" />
            <OrnamentDivider ornament={event.ornamentStyle} className="mx-auto max-w-sm" />
            <div className={cn("mx-auto mt-6 aspect-[4/3] max-w-xl overflow-hidden", surfaces.heroFrame)}>{heroMedia ?? poster}</div>
            <div className="mx-auto mt-8 max-w-2xl text-left">
              <Facts event={event} />
            </div>
          </div>
        </section>
      )
    case "Gallery":
      return (
        <section className="mx-auto max-w-7xl px-4 pt-10 sm:px-8">
          <div className="grid items-center gap-10 lg:grid-cols-[minmax(0,1fr)_minmax(0,1.25fr)] lg:gap-16">
            <div className="min-w-0 space-y-6">
              <div className="flex items-center gap-3 font-mono text-[11px] tracking-[0.2em] text-muted-foreground uppercase">
                <span>{t("eventDetail.exhibitionProgram")}</span>
                <span className="h-px flex-1 bg-border" />
                <span>{parts.month} {parts.day}</span>
              </div>
              <Title event={event} className="text-[clamp(2.35rem,7vw,4.75rem)]" />
              <OrnamentDivider ornament={event.ornamentStyle} />
              <Facts event={event} />
            </div>
            <div className={cn("relative aspect-[4/5] overflow-hidden", surfaces.heroFrame)}>
              {heroMedia ?? poster}
              <OrnamentCorners ornament={event.ornamentStyle} />
            </div>
          </div>
        </section>
      )
    case "Brutalist":
      return (
        <section className="mx-auto max-w-7xl px-4 pt-6 sm:px-8">
          <div className="relative border-[3px] border-border-strong bg-card shadow-[8px_8px_0_0_var(--border-strong)]">
            <OrnamentCorners ornament={event.ornamentStyle} />
            <div className="grid border-b-[3px] border-border-strong font-mono text-xs font-bold tracking-widest uppercase sm:grid-cols-3">
              <div className="border-b-2 border-border-strong px-4 py-2.5 sm:border-r-[3px] sm:border-b-0">{event.organizerName}</div>
              <div className="border-b-2 border-border-strong px-4 py-2.5 sm:border-r-[3px] sm:border-b-0">
                {parts.weekday} {parts.day} {parts.month} · {parts.time}
              </div>
              <div className="truncate px-4 py-2.5">{event.venueName ?? event.location}</div>
            </div>
            <div className="grid lg:grid-cols-[1.2fr_1fr]">
              <div className="min-w-0 p-6 sm:p-10">
                <Title event={event} className="text-[clamp(2.4rem,8vw,5.5rem)]" />
                <div className="mt-8">
                  <Facts event={event} />
                </div>
              </div>
              <div className="relative min-h-[20rem] border-t-[3px] border-border-strong lg:border-t-0 lg:border-l-[3px]">
                {heroMedia ?? poster}
              </div>
            </div>
          </div>
        </section>
      )
    case "Stage":
      return (
        <section className="relative mx-auto max-w-7xl px-4 pt-8 sm:px-8">
          <div
            aria-hidden
            className="pointer-events-none mx-auto mb-6 h-px w-full max-w-4xl"
            style={{ background: "linear-gradient(90deg, transparent, var(--page-accent, var(--volt)), transparent)" }}
          />
          <div className="mx-auto max-w-4xl text-center">
            <span className={surfaces.pill}>{event.organizerName}</span>
            <Title event={event} centered className="mt-5 text-[clamp(2.4rem,9vw,6.25rem)]" />
          </div>
          <div className={cn("relative mx-auto mt-10 aspect-[16/9] max-w-5xl overflow-hidden", surfaces.heroFrame)}>
            {heroMedia ?? poster}
            <OrnamentCorners ornament={event.ornamentStyle} />
          </div>
          <div className="mx-auto mt-8 max-w-3xl">
            <Facts event={event} />
          </div>
        </section>
      )
    default:
      return (
        <section className="mx-auto grid max-w-7xl gap-8 px-4 pt-6 sm:px-8 lg:grid-cols-[minmax(0,1fr)_minmax(0,1.15fr)] lg:gap-12">
          <div className="animate-rise">
            <div className={cn("relative aspect-[4/5] overflow-hidden", surfaces.heroFrame)}>
              {heroMedia ?? poster}
              <OrnamentCorners ornament={event.ornamentStyle} />
            </div>
          </div>
          <div className="animate-rise min-w-0 self-end [animation-delay:80ms]">
            <Title event={event} className="text-[clamp(2.25rem,11vw,3rem)] sm:text-6xl xl:text-7xl" />
            <div className="mt-8">
              <Facts event={event} />
            </div>
          </div>
        </section>
      )
  }
}

function ReportEventDialog({ event }: { event: EventDetail }) {
  const { t } = useI18n()
  const [open, setOpen] = useState(false)
  const [category, setCategory] = useState(0)
  const [details, setDetails] = useState("")
  const [evidenceUrl, setEvidenceUrl] = useState("")
  const [email, setEmail] = useState("")
  const [submittedRef, setSubmittedRef] = useState<string | null>(null)

  const submit = useMutation({
    mutationFn: () =>
      eventsApi.report(event.id, {
        category,
        details: details.trim(),
        evidenceUrl: evidenceUrl.trim() || null,
        reporterEmail: email.trim() || null
      }),
    onSuccess: (res) => {
      setSubmittedRef(res.referenceNumber)
      toast.success(t("eventDetail.reportReceived"), { description: t("eventDetail.reportReference", { ref: res.referenceNumber }) })
    },
    onError: (error) => toast.error(errorMessage(error))
  })

  return (
    <Dialog
      open={open}
      onOpenChange={(next) => {
        setOpen(next)
        if (!next) {
          setSubmittedRef(null)
          setDetails("")
          setEvidenceUrl("")
        }
      }}
    >
      <DialogTrigger asChild>
        <Button variant="ghost" size="sm" className="text-muted-foreground">
          <Flag className="size-3.5" /> {t("eventDetail.reportEvent")}
        </Button>
      </DialogTrigger>
      <DialogContent className="sm:max-w-md">
        <DialogHeader>
          <DialogTitle className="font-display text-2xl font-extrabold uppercase">{t("eventDetail.reportTitle")}</DialogTitle>
          <DialogDescription>
            {t("eventDetail.reportDesc")}
          </DialogDescription>
        </DialogHeader>
        {submittedRef ? (
          <div className="space-y-3 rounded-md border-2 border-border-strong bg-muted/40 p-4 text-sm">
            <p className="font-semibold">{t("eventDetail.reportLogged")}</p>
            <p className="font-mono text-xs">{t("eventDetail.reportReference", { ref: submittedRef })}</p>
          </div>
        ) : (
          <div className="space-y-3">
            <div>
              <Label htmlFor="rpt-cat">{t("eventDetail.reportCategory")}</Label>
              <select
                id="rpt-cat"
                value={category}
                onChange={(e) => setCategory(Number(e.target.value))}
                className="mt-1 h-10 w-full rounded-md border-2 border-input bg-background px-3 text-sm"
              >
                <option value={0}>{t("eventDetail.reportCatFraud")}</option>
                <option value={1}>{t("eventDetail.reportCatIllegal")}</option>
                <option value={2}>{t("eventDetail.reportCatCopyright")}</option>
                <option value={3}>{t("eventDetail.reportCatPermits")}</option>
                <option value={4}>{t("eventDetail.reportCatRegulatory")}</option>
                <option value={5}>{t("eventDetail.reportCatOther")}</option>
              </select>
            </div>
            <div>
              <Label htmlFor="rpt-details">{t("eventDetail.reportDetails")}</Label>
              <Textarea
                id="rpt-details"
                rows={4}
                maxLength={2000}
                value={details}
                onChange={(e) => setDetails(e.target.value)}
                placeholder={t("eventDetail.reportDetailsPlaceholder")}
                className="mt-1"
              />
            </div>
            <div>
              <Label htmlFor="rpt-url">{t("eventDetail.reportEvidenceUrl")}</Label>
              <Input
                id="rpt-url"
                value={evidenceUrl}
                onChange={(e) => setEvidenceUrl(e.target.value)}
                placeholder="https://..."
                className="mt-1"
              />
            </div>
            <div>
              <Label htmlFor="rpt-email">{t("eventDetail.reportEmail")}</Label>
              <Input
                id="rpt-email"
                type="email"
                value={email}
                onChange={(e) => setEmail(e.target.value)}
                placeholder="you@example.com"
                className="mt-1"
              />
            </div>
          </div>
        )}
        <DialogFooter className="gap-2">
          <Button variant="outline" onClick={() => setOpen(false)}>
            {t("common.close")}
          </Button>
          {!submittedRef && (
            <Button variant="destructive" disabled={submit.isPending || details.trim().length < 10} onClick={() => submit.mutate()}>
              {submit.isPending ? t("eventDetail.submitting") : t("eventDetail.submitReport")}
            </Button>
          )}
        </DialogFooter>
      </DialogContent>
    </Dialog>
  )
}

export function EventDetailPage() {
  const { eventId = "" } = useParams()
  const { requireAuth, prompt } = useSignInPrompt()
  const { t } = useI18n()
  const { resolvedTheme } = useTheme()

  const eventQuery = useQuery(eventQueryOptions(eventId))
  const availabilityQuery = useQuery({
    queryKey: ["availability", eventId],
    queryFn: ({ signal }) => eventsApi.availability(eventId, signal),
    enabled: eventId.length > 0,
    // Stock moves during on-sales: refresh while the page is open.
    refetchInterval: 15_000,
    staleTime: 5_000
  })
  const categoriesQuery = useQuery({ queryKey: ["categories"], queryFn: ({ signal }) => categoriesApi.list(signal), staleTime: 5 * 60_000 })

  if (eventQuery.isPending) {
    return <LoadingState rows={2} className="mx-auto max-w-7xl px-4 py-10" />
  }

  if (eventQuery.isError) {
    if (eventQuery.error instanceof ApiError && eventQuery.error.status === 410) {
      return (
        <div className="flex min-h-[60svh] flex-col items-center justify-center gap-4 px-4 text-center">
          <ShieldAlert className="size-10 text-destructive" />
          <p className="text-mega uppercase">{t("eventDetail.removed410")}</p>
          <p className="max-w-md text-muted-foreground">{eventQuery.error.detail || t("eventDetail.removed410Fallback")}</p>
          <Button asChild>
            <Link to="/events">{t("eventDetail.browseActiveEvents")}</Link>
          </Button>
        </div>
      )
    }
    if (eventQuery.error instanceof ApiError && eventQuery.error.status === 404) {
      return (
        <div className="flex min-h-[60svh] flex-col items-center justify-center gap-4 px-4 text-center">
          <p className="text-mega uppercase">{t("eventDetail.gone404")}</p>
          <p className="text-muted-foreground">{t("eventDetail.gone404Desc")}</p>
          <Button asChild>
            <Link to="/events">{t("eventDetail.browseWhatsOn")}</Link>
          </Button>
        </div>
      )
    }
    return (
      <div className="mx-auto max-w-7xl px-4 py-10">
        <ErrorState error={eventQuery.error} onRetry={() => void eventQuery.refetch()} />
      </div>
    )
  }

  const event = eventQuery.data
  const availability: EventAvailability | undefined = availabilityQuery.data
  const availableOf = (id: string) => availability?.tiers.find((t) => t.ticketTypeId === id)?.available ?? null
  const category = categoriesQuery.data?.find((c) => c.id === event.categoryId)
  const upcoming = isUpcoming(event)
  const onSale = event.status === "Published" && upcoming && (availability?.onSale ?? true)
  const leadVideo = event.images.find((m) => m.kind === "Video")
  const safeBanner = safeHttpUrl(event.heroBannerUrl)
  const safeVenueMap = safeHttpUrl(event.venueMapUrl)
  const heroMedia =
    event.layout === "Cinematic" && leadVideo ? (
      <MediaFrame media={leadVideo} autoPlay className="h-full w-full" />
    ) : safeBanner ? (
      <img src={safeBanner} alt="" className="h-full w-full object-cover" />
    ) : null
  const gallery = event.images.filter((m) => m !== leadVideo || event.layout !== "Cinematic")
  const surfaces = pageSurfaceClasses(event.surfaceStyle, event.cornerStyle)
  const headlineCase = pageHeadlineClass(event.headlineStyle)

  const share = async () => {
      const url = window.location.href
    try {
      if (navigator.share) {
        await navigator.share({ title: event.title, url })
      } else {
        await navigator.clipboard.writeText(url)
        toast.success(t("common.linkCopied"))
      }
    } catch {
      // Share sheet dismissed.
    }
  }

  return (
    <div
      style={pageThemeStyle(event, resolvedTheme)}
      className="relative isolate overflow-x-clip bg-background text-foreground [font-family:var(--font-body,var(--font-sans))]"
    >
      <TextureOverlay texture={event.texture} className="-z-10" />

      <div className="mx-auto flex max-w-7xl flex-wrap items-center justify-between gap-2 px-4 pt-6 sm:px-8">
        <Button asChild variant="ghost" size="sm" className="-ml-2">
          <Link to="/events">
            <ArrowLeft /> {t("eventDetail.allEvents")}
          </Link>
        </Button>
        <div className="flex flex-wrap items-center gap-2">
          {category && (
            <Link
              to={`/events?category=${category.id}#browse`}
              className={cn(surfaces.pill, "transition-colors hover:bg-[var(--page-accent,var(--volt))] hover:text-[var(--page-accent-fg,var(--volt-ink))]")}
            >
              {category.name}
            </Link>
          )}
          {event.status !== "Published" ? <StatusBadge status={event.status} /> : !upcoming ? <StatusBadge status="Completed" /> : null}
          <Button variant="ghost" size="sm" onClick={() => void share()}>
            <Share2 /> {t("common.share")}
          </Button>
        </div>
      </div>

      <div className="mt-6">
        <Hero event={event} heroMedia={heroMedia} />
      </div>

      <div className="mx-auto max-w-7xl space-y-20 px-4 pt-16 pb-10 sm:px-8">
        {!onSale && (
          <p className="flex items-center gap-2 rounded-md border-2 border-warning/60 bg-warning/10 px-4 py-3 text-sm font-medium">
            <Clock3 className="size-4 shrink-0 text-warning" />
            {event.status === "Canceled"
              ? t("eventDetail.canceledNotice")
              : !upcoming
                ? t("eventDetail.pastNotice")
                : t("eventDetail.pausedNotice")}
          </p>
        )}

        <section id="tickets" className="grid scroll-mt-24 gap-8 lg:grid-cols-[minmax(0,1fr)_22rem] lg:gap-12">
          <div className="min-w-0">
            <div className="mb-5 flex items-end justify-between border-b-2 border-border-strong pb-4">
              <h2 className={cn(eventDisplayClass, headlineCase, "text-4xl sm:text-5xl")}>{t("eventDetail.tickets")}</h2>
              <span className="font-mono text-xs tracking-wider text-muted-foreground uppercase">
                {dateParts(event.startAtUtc).day} {dateParts(event.startAtUtc).month} · {event.ticketTypes.length}{" "}
                {event.ticketTypes.length === 1 ? t("eventDetail.tierSingular") : t("eventDetail.tierPlural")}
              </span>
            </div>
            <div className="space-y-4">
              {event.ticketTypes.length === 0 ? (
                <p className="rounded-lg border-2 border-dashed p-10 text-center text-sm text-muted-foreground">
                  {t("eventDetail.noTicketsYet")}
                </p>
              ) : (
                [...event.ticketTypes]
                  .sort((a, b) => a.price - b.price)
                  .map((ticketType, i) => (
                    <TicketStub
                      key={ticketType.ticketTypeId}
                      ticketType={ticketType}
                      event={event}
                      available={availableOf(ticketType.ticketTypeId)}
                      index={i}
                      onSale={onSale}
                      requireAuth={requireAuth}
                    />
                  ))
              )}
            </div>
          </div>

          <aside className="space-y-4 lg:sticky lg:top-24 lg:self-start">
            {safeVenueMap && (
              <figure className={cn("overflow-hidden", surfaces.card)}>
                <a href={safeVenueMap} target="_blank" rel="noreferrer noopener" aria-label={t("eventDetail.openFloorPlan")}>
                  <img src={safeVenueMap} alt={t("eventDetail.venueMapAlt", { name: event.venueName ?? event.title })} loading="lazy" className="w-full object-contain" />
                </a>
                <figcaption className="border-t-2 border-border-strong px-4 py-2 font-mono text-[10px] tracking-widest uppercase">
                  {t("eventDetail.floorPlanCaption")}
                </figcaption>
              </figure>
            )}
            <div className={cn("p-5", surfaces.card)}>
              <p className="label-micro">{t("eventDetail.goodToKnow")}</p>
              <ul className="mt-4 space-y-3 text-sm">
                <li className="flex gap-3">
                  <Timer className="size-4 shrink-0 text-[var(--page-accent,var(--flare))]" /> {t("eventDetail.hold15")}
                </li>
                <li className="flex gap-3">
                  <ShieldCheck className="size-4 shrink-0 text-[var(--page-accent,var(--flare))]" /> {t("eventDetail.autoRefund")}
                </li>
                {event.ticketTypes.some((tier) => tier.price > 0) && (
                  <li className="flex gap-3">
                    <Undo2 className="size-4 shrink-0 text-[var(--page-accent,var(--flare))]" /> <RefundPromise event={event} />
                  </li>
                )}
                <li className="flex gap-3">
                  <Ticket className="size-4 shrink-0 text-[var(--page-accent,var(--flare))]" /> {t("eventDetail.safeTransfer")}
                </li>
              </ul>
            </div>
            <Link
              to={`/o/${event.organizerSlug}`}
              className={cn("group flex items-center justify-between gap-3 p-5 transition-colors hover:bg-muted", surfaces.card)}
            >
              <div>
                <p className="label-micro">{t("eventDetail.organizerSeller")}</p>
                <p className="mt-1 flex items-center gap-1.5 font-display text-xl font-extrabold">
                  {event.organizerName} <BadgeCheck className="size-4 text-sky" aria-hidden />
                </p>
                <p className="mt-1 text-xs text-muted-foreground">{t("eventDetail.organizerResponsibility")}</p>
              </div>
              <span className="font-mono text-xs font-semibold tracking-wider uppercase group-hover:underline">{t("eventDetail.moreEvents")}</span>
            </Link>
            <div className="flex justify-end">
              <ReportEventDialog event={event} />
            </div>
          </aside>
        </section>
      </div>

      <ContentSections
        blocks={event.contentBlocks}
        page={event}
        about={
          <section aria-labelledby="about-title" className="grid gap-8 lg:grid-cols-[minmax(0,1fr)_minmax(0,1.2fr)]">
            <div>
              <h2 id="about-title" className={cn(eventDisplayClass, headlineCase, "text-4xl sm:text-5xl")}>
                {t("eventDetail.about")}
              </h2>
              <OrnamentDivider ornament={event.ornamentStyle} />
              <p className="mt-5 text-[17px] leading-relaxed whitespace-pre-line">{event.description}</p>
            </div>
            {gallery.length > 0 && <MediaGallery media={gallery} />}
          </section>
        }
        venue={<VenueSection event={event} />}
      />

      {prompt}
    </div>
  )
}
