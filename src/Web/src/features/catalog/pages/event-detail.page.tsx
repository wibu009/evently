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
  Timer
} from "lucide-react"

import { cartApi } from "@/features/cart"
import { categoriesApi, eventsApi } from "../api"
import { waitingListApi } from "@/features/waiting-list"
import type { EventAvailability, EventDetail, TicketTypeResponse } from "../types"
import { useAuthContext, useSignInPrompt } from "@/features/auth"
import { EventPoster } from "@/shared/brand/poster"
import { ErrorState, LoadingState, StatusBadge } from "@/shared/components/states"
import { Button } from "@/shared/ui/button"
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle, DialogTrigger } from "@/shared/ui/dialog"
import { Input } from "@/shared/ui/input"
import { Label } from "@/shared/ui/label"
import { Textarea } from "@/shared/ui/textarea"
import { dateParts, isUpcoming, paletteFor } from "../catalog"
import { eventDisplayClass, eventThemeStyle, TextureOverlay } from "../event-theme"
import { MediaFrame, MediaGallery } from "../event-media"
import { VenueSection } from "../event-venue"
import { formatEventDate, formatMoney } from "@/shared/lib/format"
import { ApiError, errorMessage } from "@/shared/lib/http"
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
  const [quantity, setQuantity] = useState(1)
  const soldOut = available !== null && available <= 0
  const max = Math.max(1, Math.min(ticketType.maxPerOrder || 10, available ?? 1))
  const stripe = ticketType.color ?? paletteFor(ticketType.ticketTypeId).bg
  const onSaleNow = ticketType.compareAtPrice !== null && ticketType.compareAtPrice > ticketType.price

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
      toast.success(`${quantity} × ${ticketType.name} in your cart`, {
        description: "Check out to lock them in for 15 minutes.",
        action: { label: "View cart", onClick: () => void navigate("/cart") }
      })
      setQuantity(1)
      void queryClient.invalidateQueries({ queryKey: ["cart"] })
      refreshStock()
    },
    onError: (error) => {
      if (error instanceof ApiError && error.title === "Carts.DifferentOrganizer") {
        toast.error("One organizer per checkout", {
          description: "Your cart holds tickets from another organizer. Check those out first, or clear the cart.",
          action: { label: "Open cart", onClick: () => void navigate("/cart") }
        })
      } else {
        toast.error(errorMessage(error, "Could not add to cart"))
      }
      refreshStock()
    }
  })

  const join = useMutation({
    mutationFn: waitingListApi.join,
    onSuccess: () => {
      toast.success("You’re on the waiting list", { description: "We’ll ping you the moment tickets come back." })
      void queryClient.invalidateQueries({ queryKey: ["waiting-list"] })
    },
    onError: (error) => toast.error(errorMessage(error, "Could not join the waiting list"))
  })

  const leave = useMutation({
    mutationFn: waitingListApi.leave,
    onSuccess: () => {
      toast.info("You left the waiting list")
      void queryClient.invalidateQueries({ queryKey: ["waiting-list"] })
    },
    onError: (error) => toast.error(errorMessage(error, "Could not leave the waiting list"))
  })

  return (
    <article
      className={cn("ticket-edge animate-rise relative overflow-hidden bg-card text-card-foreground", !onSale && "opacity-70")}
      style={{ animationDelay: `${index * 70}ms` }}
      aria-label={ticketType.name}
    >
      <div
        className="absolute inset-y-0 left-0 w-2.5"
        style={{ background: ticketType.backgroundImageUrl ? `center/cover url(${ticketType.backgroundImageUrl})` : stripe }}
        aria-hidden
      />
      <div className="grid sm:grid-cols-[1fr_auto]">
        <div className="py-5 pr-5 pl-8">
          <div className="flex flex-wrap items-center gap-2">
            <h3 className="font-display text-2xl font-extrabold tracking-tight">{ticketType.name}</h3>
            {ticketType.zone && (
              <span className="rounded-full border-2 border-border-strong px-2 py-0.5 font-mono text-[10px] font-bold tracking-widest uppercase">
                <MapPin className="mr-1 inline size-3" />
                {ticketType.zone}
              </span>
            )}
            {soldOut ? (
              <span className="rounded-full border-2 border-destructive px-2 py-0.5 font-mono text-[10px] font-bold tracking-widest text-destructive uppercase">Sold out</span>
            ) : available !== null && available <= 20 ? (
              <span className="rounded-full border-2 border-flare bg-flare/10 px-2 py-0.5 font-mono text-[10px] font-bold tracking-widest text-flare uppercase">
                {available} left
              </span>
            ) : null}
          </div>
          {ticketType.description && <p className="mt-2 max-w-prose text-sm text-muted-foreground">{ticketType.description}</p>}
          <p className="mt-4 flex items-baseline gap-3">
            <span className="font-display text-4xl font-extrabold tracking-tighter tabular-nums">
              {ticketType.price === 0 ? "Free" : formatMoney(ticketType.price, ticketType.currency)}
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
            <span className="font-mono text-xs tracking-wider text-muted-foreground uppercase">Sales closed</span>
          ) : soldOut ? (
            joined ? (
              <div className="flex items-center gap-2">
                <span className="flex items-center gap-1 font-mono text-xs font-bold tracking-wider text-success uppercase">
                  <Check className="size-4" /> Queued
                </span>
                <Button variant="outline" size="sm" disabled={leave.isPending} onClick={() => leave.mutate(ticketType.ticketTypeId)}>
                  Leave
                </Button>
              </div>
            ) : (
              <Button variant="outline" disabled={join.isPending} onClick={() => requireAuth(() => join.mutate(ticketType.ticketTypeId))}>
                <BellRing /> Notify me
              </Button>
            )
          ) : (
            <>
              <div className="flex items-center rounded-md border-2 border-border-strong" role="group" aria-label={`Quantity for ${ticketType.name}`}>
                <button type="button" className="flex size-9 items-center justify-center disabled:opacity-30" aria-label="Decrease quantity" disabled={quantity <= 1} onClick={() => setQuantity((q) => Math.max(1, q - 1))}>
                  <Minus className="size-4" />
                </button>
                <span key={quantity} className="animate-pop w-8 text-center font-mono font-bold tabular-nums" aria-live="polite">
                  {quantity}
                </span>
                <button type="button" className="flex size-9 items-center justify-center disabled:opacity-30" aria-label="Increase quantity" disabled={quantity >= max} onClick={() => setQuantity((q) => Math.min(max, q + 1))}>
                  <Plus className="size-4" />
                </button>
              </div>
              <Button
                variant="volt"
                className="flex-1 sm:flex-none"
                disabled={addToCart.isPending || available === null}
                onClick={() => requireAuth(() => addToCart.mutate({ ticketTypeId: ticketType.ticketTypeId, quantity }))}
              >
                <Ticket /> {addToCart.isPending ? "Adding…" : "Add"}
              </Button>
            </>
          )}
        </div>
      </div>

      {ticketType.perks.length > 0 && (
        <ul className="grid gap-px border-t-2 border-dashed border-border bg-border sm:grid-cols-2">
          {ticketType.perks.map((perk, i) => (
            <li key={`${perk.title}-${i}`} className="flex gap-3 bg-card py-3 pr-4 pl-8">
              {perk.imageUrl ? (
                <img src={perk.imageUrl} alt="" loading="lazy" className="size-14 shrink-0 rounded-md border-2 border-border-strong object-cover" />
              ) : (
                <span className="flex size-14 shrink-0 items-center justify-center rounded-md border-2 border-border-strong bg-muted">
                  {perk.kind === "Gift" ? <Gift className="size-5 text-flare" /> : <Sparkles className="size-5 text-flare" />}
                </span>
              )}
              <div className="min-w-0">
                <p className="text-sm font-bold">
                  <span className="mr-1.5 font-mono text-[10px] tracking-widest text-muted-foreground uppercase">{perk.kind === "Gift" ? "Gift" : "Perk"}</span>
                  {perk.title}
                </p>
                {perk.detail && <p className="mt-0.5 text-xs text-muted-foreground">{perk.detail}</p>}
              </div>
            </li>
          ))}
        </ul>
      )}
    </article>
  )
}

function Facts({ event }: { event: EventDetail }) {
  return (
    <dl className="grid gap-px overflow-hidden rounded-lg border-2 border-border-strong bg-border-strong sm:grid-cols-2">
      <div className="flex gap-3 bg-card p-4">
        <CalendarClock className="mt-0.5 size-5 shrink-0 text-flare" />
        <div>
          <dt className="label-micro">When</dt>
          <dd className="mt-1 text-sm font-semibold">{formatEventDate(event.startAtUtc, event.endAtUtc)}</dd>
        </div>
      </div>
      <a href="#venue" className="flex gap-3 bg-card p-4 hover:bg-muted">
        <MapPin className="mt-0.5 size-5 shrink-0 text-flare" />
        <div>
          <dt className="label-micro">Where</dt>
          <dd className="mt-1 text-sm font-semibold">{event.venueName ?? event.location}</dd>
        </div>
      </a>
    </dl>
  )
}

function Title({ event, className }: { event: EventDetail; className?: string }) {
  return (
    <>
      <h1 className={cn(eventDisplayClass, "uppercase hyphens-auto [overflow-wrap:break-word]", className)}>{event.title}</h1>
      {event.tagline && <p className="mt-4 max-w-2xl text-xl font-medium text-balance text-muted-foreground sm:text-2xl">{event.tagline}</p>}
    </>
  )
}

/**
 * The organizer picked one of four page layouts; each frames the same content differently.
 * On phones the title scales with the screen: a single long word ("MASTERCLASS") at a fixed 60px was wider
 * than a 375px viewport and made the whole page scroll sideways.
 */
function Hero({ event, heroMedia }: { event: EventDetail; heroMedia: React.ReactNode }) {
  const poster = <EventPoster event={{ ...event, coverImageUrl: event.heroBannerUrl ?? event.images.find((i) => i.kind === "Image")?.imageUrl ?? null }} size="lg" className="h-full w-full" />

  switch (event.layout) {
    case "Cinematic":
      return (
        <section className="relative isolate -mt-px min-h-[78svh] overflow-hidden border-b-2 border-border-strong bg-ink text-paper">
          <div className="absolute inset-0 -z-10">{heroMedia ?? poster}</div>
          <div className="absolute inset-0 -z-10 bg-gradient-to-t from-black/90 via-black/40 to-black/10" aria-hidden />
          <div className="mx-auto flex min-h-[78svh] max-w-7xl flex-col justify-end px-4 pt-24 pb-12 sm:px-8">
            <h1 className={cn(eventDisplayClass, "text-[clamp(2.25rem,12vw,3.75rem)] uppercase hyphens-auto [overflow-wrap:break-word] sm:text-8xl xl:text-[9rem]")}>{event.title}</h1>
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
          <p className="label-micro">Presented by {event.organizerName}</p>
          <Title event={event} className="mt-4 text-[clamp(2.25rem,12vw,3.75rem)] sm:text-8xl xl:text-[8.5rem]" />
          <div className="mt-10 aspect-[21/9] overflow-hidden rounded-lg border-2 border-border-strong">{heroMedia ?? poster}</div>
          <div className="mt-8 max-w-3xl">
            <Facts event={event} />
          </div>
        </section>
      )
    case "Split":
      return (
        <section className="grid border-b-2 border-border-strong lg:min-h-[82svh] lg:grid-cols-2">
          <div className="relative flex flex-col justify-end gap-6 px-4 py-12 sm:px-8 lg:px-12">
            <Title event={event} className="text-[clamp(2.25rem,12vw,3.75rem)] sm:text-7xl xl:text-8xl" />
            <Facts event={event} />
          </div>
          <div className="relative min-h-[50svh] border-t-2 border-border-strong lg:border-t-0 lg:border-l-2">{heroMedia ?? poster}</div>
        </section>
      )
    default:
      return (
        <section className="mx-auto grid max-w-7xl gap-8 px-4 pt-6 sm:px-8 lg:grid-cols-[minmax(0,1fr)_minmax(0,1.15fr)] lg:gap-12">
          <div className="animate-rise">
            <div className="aspect-[4/5] overflow-hidden rounded-lg border-2 border-border-strong shadow-hard">{heroMedia ?? poster}</div>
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
      toast.success("Report received", { description: `Reference ${res.referenceNumber}` })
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
          <Flag className="size-3.5" /> Report event
        </Button>
      </DialogTrigger>
      <DialogContent className="sm:max-w-md">
        <DialogHeader>
          <DialogTitle className="font-display text-2xl font-extrabold uppercase">Report listing</DialogTitle>
          <DialogDescription>
            Submit a notice-and-takedown report for fraud, unlawful activity, missing permits, or copyright infringement.
          </DialogDescription>
        </DialogHeader>
        {submittedRef ? (
          <div className="space-y-3 rounded-md border-2 border-border-strong bg-muted/40 p-4 text-sm">
            <p className="font-semibold">Your report has been logged for compliance review.</p>
            <p className="font-mono text-xs">Reference: {submittedRef}</p>
          </div>
        ) : (
          <div className="space-y-3">
            <div>
              <Label htmlFor="rpt-cat">Category</Label>
              <select
                id="rpt-cat"
                value={category}
                onChange={(e) => setCategory(Number(e.target.value))}
                className="mt-1 h-10 w-full rounded-md border-2 border-input bg-background px-3 text-sm"
              >
                <option value={0}>Fraud / misleading listing</option>
                <option value={1}>Illegal content or activity</option>
                <option value={2}>Copyright / trademark infringement</option>
                <option value={3}>Missing permits or safety violations</option>
                <option value={4}>Regulatory or court order</option>
                <option value={5}>Other policy violation</option>
              </select>
            </div>
            <div>
              <Label htmlFor="rpt-details">Details (min 10 characters)</Label>
              <Textarea
                id="rpt-details"
                rows={4}
                maxLength={2000}
                value={details}
                onChange={(e) => setDetails(e.target.value)}
                placeholder="Describe the issue clearly with dates or evidence."
                className="mt-1"
              />
            </div>
            <div>
              <Label htmlFor="rpt-url">Supporting evidence URL (optional)</Label>
              <Input
                id="rpt-url"
                value={evidenceUrl}
                onChange={(e) => setEvidenceUrl(e.target.value)}
                placeholder="https://..."
                className="mt-1"
              />
            </div>
            <div>
              <Label htmlFor="rpt-email">Contact email (optional)</Label>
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
            Close
          </Button>
          {!submittedRef && (
            <Button variant="destructive" disabled={submit.isPending || details.trim().length < 10} onClick={() => submit.mutate()}>
              {submit.isPending ? "Submitting…" : "Submit report"}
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
          <p className="text-mega uppercase">Event removed.</p>
          <p className="max-w-md text-muted-foreground">{eventQuery.error.detail || "This listing was removed for policy or legal compliance reasons."}</p>
          <Button asChild>
            <Link to="/events">Browse active events</Link>
          </Button>
        </div>
      )
    }
    if (eventQuery.error instanceof ApiError && eventQuery.error.status === 404) {
      return (
        <div className="flex min-h-[60svh] flex-col items-center justify-center gap-4 px-4 text-center">
          <p className="text-mega uppercase">Gone.</p>
          <p className="text-muted-foreground">This event doesn’t exist or was taken down.</p>
          <Button asChild>
            <Link to="/events">Browse what’s on</Link>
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
  const heroMedia =
    event.layout === "Cinematic" && leadVideo ? (
      <MediaFrame media={leadVideo} autoPlay className="h-full w-full" />
    ) : event.heroBannerUrl ? (
      <img src={event.heroBannerUrl} alt="" className="h-full w-full object-cover" />
    ) : null
  const gallery = event.images.filter((m) => m !== leadVideo || event.layout !== "Cinematic")

  const share = async () => {
    const url = window.location.href
    try {
      if (navigator.share) {
        await navigator.share({ title: event.title, url })
      } else {
        await navigator.clipboard.writeText(url)
        toast.success("Link copied")
      }
    } catch {
      // Share sheet dismissed.
    }
  }

  return (
    <div style={eventThemeStyle(event)} className="relative isolate bg-background text-foreground">
      <TextureOverlay texture={event.texture} className="-z-10" />

      <div className="mx-auto flex max-w-7xl items-center justify-between px-4 pt-6 sm:px-8">
        <Button asChild variant="ghost" size="sm" className="-ml-2">
          <Link to="/events">
            <ArrowLeft /> All events
          </Link>
        </Button>
        <div className="flex items-center gap-2">
          {category && (
            <Link to={`/events?category=${category.id}#browse`} className="rounded-full border-2 border-border-strong px-3 py-1 font-mono text-[11px] font-semibold tracking-widest uppercase hover:bg-volt hover:text-volt-ink">
              {category.name}
            </Link>
          )}
          {event.status !== "Published" ? <StatusBadge status={event.status} /> : !upcoming ? <StatusBadge status="Completed" /> : null}
          <Button variant="ghost" size="sm" onClick={() => void share()}>
            <Share2 /> Share
          </Button>
        </div>
      </div>

      <div className="mt-6">
        <Hero event={event} heroMedia={heroMedia} />
      </div>

      <div className="mx-auto max-w-7xl space-y-20 px-4 py-16 sm:px-8">
        {!onSale && (
          <p className="flex items-center gap-2 rounded-md border-2 border-warning/60 bg-warning/10 px-4 py-3 text-sm font-medium">
            <Clock3 className="size-4 shrink-0 text-warning" />
            {event.status === "Canceled"
              ? "This event was canceled. Paid orders are refunded automatically."
              : !upcoming
                ? "This event has already happened — ticket sales are closed."
                : "Ticket sales are paused for this event."}
          </p>
        )}

        <section id="tickets" className="grid scroll-mt-24 gap-8 lg:grid-cols-[minmax(0,1fr)_22rem] lg:gap-12">
          <div className="min-w-0">
            <div className="mb-5 flex items-end justify-between border-b-2 border-border-strong pb-4">
              <h2 className={cn(eventDisplayClass, "text-5xl uppercase")}>Tickets</h2>
              <span className="font-mono text-xs tracking-wider text-muted-foreground uppercase">
                {dateParts(event.startAtUtc).day} {dateParts(event.startAtUtc).month} · {event.ticketTypes.length} {event.ticketTypes.length === 1 ? "tier" : "tiers"}
              </span>
            </div>
            <div className="space-y-4">
              {event.ticketTypes.length === 0 ? (
                <p className="rounded-lg border-2 border-dashed p-10 text-center text-sm text-muted-foreground">No tickets have been released for this event yet.</p>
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
            {event.venueMapUrl && (
              <figure className="overflow-hidden rounded-lg border-2 border-border-strong bg-card">
                <a href={event.venueMapUrl} target="_blank" rel="noreferrer noopener" aria-label="Open the venue map full size">
                  <img src={event.venueMapUrl} alt={`Venue map of ${event.venueName ?? event.title}`} loading="lazy" className="w-full object-contain" />
                </a>
                <figcaption className="border-t-2 border-border-strong px-4 py-2 font-mono text-[10px] tracking-widest uppercase">Floor plan · zones match the tiers</figcaption>
              </figure>
            )}
            <div className="rounded-lg border-2 border-border-strong bg-card p-5">
              <p className="label-micro">Good to know</p>
              <ul className="mt-4 space-y-3 text-sm">
                <li className="flex gap-3"><Timer className="size-4 shrink-0 text-flare" /> Tickets are held for 15 minutes after checkout while you pay.</li>
                <li className="flex gap-3"><ShieldCheck className="size-4 shrink-0 text-flare" /> Canceled event? Your refund is automatic.</li>
                <li className="flex gap-3"><Ticket className="size-4 shrink-0 text-flare" /> Send a ticket to a friend — it only moves once they accept.</li>
              </ul>
            </div>
            <Link to={`/o/${event.organizerSlug}`} className="group flex items-center justify-between gap-3 rounded-lg border-2 border-border-strong bg-card p-5 hover:bg-muted">
              <div>
                <p className="label-micro">Organizer · Seller of record</p>
                <p className="mt-1 flex items-center gap-1.5 font-display text-xl font-extrabold">
                  {event.organizerName} <BadgeCheck className="size-4 text-sky" aria-hidden />
                </p>
                <p className="mt-1 text-xs text-muted-foreground">Responsible for event content, permits, and refunds.</p>
              </div>
              <span className="font-mono text-xs font-semibold tracking-wider uppercase group-hover:underline">More events →</span>
            </Link>
            <div className="flex justify-end">
              <ReportEventDialog event={event} />
            </div>
          </aside>
        </section>

        <section aria-labelledby="about-title" className="grid gap-8 lg:grid-cols-[minmax(0,1fr)_minmax(0,1.2fr)]">
          <div>
            <h2 id="about-title" className={cn(eventDisplayClass, "text-5xl uppercase")}>About</h2>
            <p className="mt-5 text-[17px] leading-relaxed whitespace-pre-line">{event.description}</p>
          </div>
          {gallery.length > 0 && <MediaGallery media={gallery} />}
        </section>

        <div id="venue" className="scroll-mt-24">
          <VenueSection event={event} />
        </div>
      </div>

      {prompt}
    </div>
  )
}
