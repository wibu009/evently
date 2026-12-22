import { Link } from "react-router"
import { ArrowRight, BadgePercent, BarChart3, BellRing, ImagePlus, Lock, Palette, RefreshCcw, ScanLine, Send, ShieldCheck, Timer } from "lucide-react"

import { Marquee, Star } from "@/shared/brand/marquee"
import { Button } from "@/shared/ui/button"
import { useAuthContext, usePermissions } from "@/shared/auth"
import { cn } from "@/shared/lib/utils"
const features = [
  {
    icon: Lock,
    title: "Never oversell",
    body: "Stock is reserved with row-level locks the moment a fan checks out. Two buyers can’t get the last ticket."
  },
  {
    icon: Timer,
    title: "15-minute holds",
    body: "Unpaid reservations expire on their own and the seats go straight back on sale — no manual clean-up."
  },
  {
    icon: ScanLine,
    title: "Door mode",
    body: "Scan QR codes from any phone. Valid, duplicate and forged tickets are told apart instantly."
  },
  {
    icon: BarChart3,
    title: "Live numbers",
    body: "Tickets sold, people inside, duplicate attempts — per event, while the doors are open."
  },
  {
    icon: BellRing,
    title: "Waiting lists",
    body: "Sold out isn’t the end. Fans queue up and are notified first when tickets come back."
  },
  {
    icon: BadgePercent,
    title: "Promo codes",
    body: "Percentage or fixed discounts, redemption caps and validity windows."
  },
  {
    icon: RefreshCcw,
    title: "Refunds that run themselves",
    body: "Cancel an event and every paid order is refunded and every ticket voided — as one tracked workflow."
  },
  {
    icon: Palette,
    title: "Your look, your tickets",
    body: "Hero banners, image galleries, accent colours and custom-designed ticket types for every show."
  },
  {
    icon: Send,
    title: "Transferable tickets",
    body: "Fans hand tickets to friends inside the app instead of screenshots that get scanned twice."
  }
]

const flow = [
  { step: "Create", detail: "Draft the event, add ticket types and artwork" },
  { step: "Publish", detail: "It goes live on the public calendar" },
  { step: "Sell", detail: "Checkout reserves stock, payment confirms it" },
  { step: "Scan", detail: "Door mode admits each ticket exactly once" },
  { step: "Settle", detail: "Mark complete — or cancel and auto-refund" }
]

export function OrganizersPage() {
  const { isAuthenticated, register, login } = useAuthContext()
  const has = usePermissions()
  const canManage = has("events:update")

  const cta = (variant: "volt" | "default") => canManage ? (
    <Button asChild variant={variant} size="xl">
      <Link to="/admin/events/new">
        Create an event <ArrowRight />
      </Link>
    </Button>
  ) : isAuthenticated ? (
    <Button asChild variant={variant} size="xl">
      <Link to="/events">
        Explore the calendar <ArrowRight />
      </Link>
    </Button>
  ) : (
    <Button variant={variant} size="xl" onClick={() => void register("/organizers")}>
      Get started free <ArrowRight />
    </Button>
  )

  return (
    <div>
      <section className="relative overflow-hidden border-b-2 border-border-strong bg-ink text-paper">
        <div aria-hidden className="absolute inset-0 opacity-25 [background-image:linear-gradient(var(--volt)_1px,transparent_1px),linear-gradient(90deg,var(--volt)_1px,transparent_1px)] [background-size:48px_48px] [mask-image:radial-gradient(ellipse_at_70%_30%,black,transparent_70%)]" />
        <div className="relative mx-auto max-w-[90rem] px-4 pt-16 pb-20 sm:px-6 lg:px-10 lg:pt-24 lg:pb-28">
          <p className="animate-rise font-mono text-xs font-semibold tracking-[0.2em] text-volt uppercase">Evently for organizers</p>
          <h1 className="text-mega animate-rise mt-6 max-w-6xl uppercase [animation-delay:80ms]">
            Sell out.
            <br />
            <span className="text-volt">Not over.</span>
          </h1>
          <p className="animate-rise mt-8 max-w-xl text-lg leading-relaxed text-paper/70 [animation-delay:160ms]">
            The ticketing back office for people who run real rooms — from 16-seat pottery classes to three-day festivals.
          </p>
          <div className="animate-rise mt-10 flex flex-wrap gap-3 [animation-delay:220ms]">
            {cta("volt")}
            {!isAuthenticated && (
              <Button variant="outline" size="xl" className="border-paper bg-transparent text-paper hover:bg-paper/10" onClick={() => void login("/admin")}>
                I already have an account
              </Button>
            )}
          </div>
        </div>
      </section>

      <Marquee className="border-b-2 border-border-strong bg-volt py-3 text-volt-ink" duration={34} reverse>
        {["No oversells", "Fast doors", "Live stats", "Auto refunds", "Waiting lists", "Promo codes"].map((word) => (
          <span key={word} className="flex items-center gap-6 px-6 font-display text-2xl font-extrabold tracking-tight uppercase">
            {word} <Star className="size-4" />
          </span>
        ))}
      </Marquee>

      <section className="mx-auto max-w-[90rem] px-4 py-20 sm:px-6 lg:px-10">
        <p className="label-micro">
          <span className="text-flare">01</span> — The kit
        </p>
        <h2 className="text-display mt-3 max-w-3xl text-4xl uppercase sm:text-6xl">Everything between “on sale” and “last call”.</h2>
        <div className="mt-12 grid gap-px overflow-hidden rounded-lg border-2 border-border-strong bg-border-strong sm:grid-cols-2 lg:grid-cols-3">
          {features.map((feature, i) => (
            <article key={feature.title} className="group animate-rise bg-card p-6 transition-colors hover:bg-volt hover:text-volt-ink sm:p-8" style={{ animationDelay: `${i * 40}ms` }}>
              <feature.icon className="size-6" />
              <h3 className="mt-6 font-display text-2xl font-extrabold tracking-tight">{feature.title}</h3>
              <p className="mt-2 text-sm leading-relaxed text-muted-foreground group-hover:text-volt-ink/75">{feature.body}</p>
            </article>
          ))}
        </div>
      </section>

      <section className="border-y-2 border-border-strong bg-secondary/50">
        <div className="mx-auto max-w-[90rem] px-4 py-20 sm:px-6 lg:px-10">
          <p className="label-micro">
            <span className="text-flare">02</span> — The run of show
          </p>
          <h2 className="text-display mt-3 text-4xl uppercase sm:text-6xl">From draft to doors.</h2>
          <ol className="mt-12 grid gap-4 md:grid-cols-5">
            {flow.map((item, i) => (
              <li key={item.step} className="relative">
                <div className={cn("flex h-full flex-col rounded-lg border-2 border-border-strong p-5", i === flow.length - 1 ? "bg-volt text-volt-ink" : "bg-card")}>
                  <span className="font-mono text-xs font-bold tracking-widest">{String(i + 1).padStart(2, "0")}</span>
                  <span className="mt-6 font-display text-3xl font-extrabold tracking-tight uppercase">{item.step}</span>
                  <span className={cn("mt-2 text-sm leading-relaxed", i === flow.length - 1 ? "text-volt-ink/75" : "text-muted-foreground")}>{item.detail}</span>
                </div>
                {i < flow.length - 1 && (
                  <ArrowRight aria-hidden className="absolute top-1/2 -right-[1.1rem] z-10 hidden size-5 -translate-y-1/2 rounded-full bg-background md:block" />
                )}
              </li>
            ))}
          </ol>
        </div>
      </section>

      <section className="mx-auto grid max-w-[90rem] gap-10 px-4 py-20 sm:px-6 lg:grid-cols-2 lg:px-10">
        <div>
          <p className="label-micro">
            <span className="text-flare">03</span> — Door mode
          </p>
          <h2 className="text-display mt-3 text-4xl uppercase sm:text-6xl">Built for the crush at 9pm.</h2>
          <p className="mt-5 max-w-lg leading-relaxed text-muted-foreground">
            Check-in is a single indexed lookup per scan, idempotent by ticket code, so a crowded entrance never waits on the server. Scanners debounce the same code and keep running if one request fails.
          </p>
          <ul className="mt-8 space-y-3">
            {[
              [ShieldCheck, "Forged and voided tickets rejected"],
              [ScanLine, "Duplicate scans flagged with the original time"],
              [ImagePlus, "Works on any phone camera — no hardware"]
            ].map(([Icon, text]) => {
              const I = Icon as typeof ShieldCheck
              return (
                <li key={text as string} className="flex items-center gap-3 font-medium">
                  <span className="flex size-8 items-center justify-center rounded-md border-2 border-border-strong bg-volt text-volt-ink">
                    <I className="size-4" />
                  </span>
                  {text as string}
                </li>
              )
            })}
          </ul>
        </div>
        <div className="relative flex items-center justify-center">
          <div className="ticket-edge w-full max-w-sm bg-ink p-6 text-paper [--notch-y:68%]">
            <div className="relative aspect-square overflow-hidden rounded-md border-2 border-paper/30 [--scan-h:100%]">
              <div aria-hidden className="absolute inset-6 rounded-sm border-2 border-dashed border-volt/70" />
              <div aria-hidden className="absolute inset-x-0 top-0 h-0.5 bg-volt shadow-[0_0_18px_4px_var(--volt)] [animation:scan_2.6s_ease-in-out_infinite]" />
              <div className="absolute inset-0 grid place-items-center">
                <span className="animate-stamp rounded-md border-[3px] border-volt px-4 py-1.5 font-display text-3xl font-extrabold tracking-tight text-volt uppercase">Admitted</span>
              </div>
            </div>
            <div className="perforation my-5 opacity-40" />
            <div className="flex items-center justify-between font-mono text-xs">
              <span className="text-paper/60">GATE A · 21:04</span>
              <span className="text-volt">1,284 IN</span>
            </div>
          </div>
        </div>
      </section>

      <section className="px-4 sm:px-6 lg:px-10">
        <div className="mx-auto flex max-w-[90rem] flex-col items-start gap-8 rounded-md border-2 border-ink bg-volt p-8 text-volt-ink [--border-strong:var(--ink)] [--primary-foreground:var(--paper)] [--primary:var(--ink)] sm:p-12 lg:flex-row lg:items-end lg:justify-between lg:p-16">
          <h2 className="font-display text-5xl leading-[var(--leading-display)] font-extrabold tracking-[-0.035em] uppercase sm:text-7xl">
            Your next show
            <br />
            starts here.
          </h2>
          {cta("default")}
        </div>
      </section>
    </div>
  )
}
