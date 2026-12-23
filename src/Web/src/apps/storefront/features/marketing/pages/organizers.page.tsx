import { Link } from "react-router"
import { ArrowRight, BadgePercent, BarChart3, BellRing, ImagePlus, Lock, Palette, RefreshCcw, ScanLine, Send, ShieldCheck, Timer } from "lucide-react"

import { Marquee, Star } from "@/shared/brand/marquee"
import { Button } from "@/shared/ui/button"
import { useAuthContext, usePermissions } from "@/shared/auth"
import { useI18n } from "@/shared/i18n"
import { config } from "@/shared/lib/config"
import { cn } from "@/shared/lib/utils"
const features = [
  { icon: Lock, title: "pitch.features.stock", body: "pitch.features.stockBody" },
  { icon: Timer, title: "pitch.features.holds", body: "pitch.features.holdsBody" },
  { icon: ScanLine, title: "pitch.features.scan", body: "pitch.features.scanBody" },
  { icon: BarChart3, title: "pitch.features.live", body: "pitch.features.liveBody" },
  { icon: BellRing, title: "pitch.features.queue", body: "pitch.features.queueBody" },
  { icon: BadgePercent, title: "pitch.features.promo", body: "pitch.features.promoBody" },
  { icon: RefreshCcw, title: "pitch.features.refunds", body: "pitch.features.refundsBody" },
  { icon: Palette, title: "pitch.features.look", body: "pitch.features.lookBody" },
  { icon: Send, title: "pitch.features.transfer", body: "pitch.features.transferBody" }
] as const

const flow = [
  { step: "pitch.flow.create", detail: "pitch.flow.createBody" },
  { step: "pitch.flow.publish", detail: "pitch.flow.publishBody" },
  { step: "pitch.flow.sell", detail: "pitch.flow.sellBody" },
  { step: "pitch.flow.scan", detail: "pitch.flow.scanBody" },
  { step: "pitch.flow.settle", detail: "pitch.flow.settleBody" }
] as const

const words = ["pitch.words.a", "pitch.words.b", "pitch.words.c", "pitch.words.d", "pitch.words.e", "pitch.words.f"] as const

export function OrganizersPage() {
  const { t } = useI18n()
  const { isAuthenticated, register } = useAuthContext()
  const has = usePermissions()
  const canManage = has("events:update")

  const cta = (variant: "volt" | "default") => canManage ? (
    <Button asChild variant={variant} size="xl">
      <a href={`${config.studioUrl}/events/new`}>
        {t("pitch.create")} <ArrowRight />
      </a>
    </Button>
  ) : isAuthenticated ? (
    <Button asChild variant={variant} size="xl">
      <Link to="/events">
        {t("pitch.explore")} <ArrowRight />
      </Link>
    </Button>
  ) : (
    <Button variant={variant} size="xl" onClick={() => void register("/organizers")}>
      {t("pitch.start")} <ArrowRight />
    </Button>
  )

  return (
    <div>
      <section className="relative overflow-hidden border-b-2 border-border-strong bg-ink text-paper">
        <div aria-hidden className="absolute inset-0 opacity-25 [background-image:linear-gradient(var(--volt)_1px,transparent_1px),linear-gradient(90deg,var(--volt)_1px,transparent_1px)] [background-size:48px_48px] [mask-image:radial-gradient(ellipse_at_70%_30%,black,transparent_70%)]" />
        <div className="relative mx-auto max-w-[90rem] px-4 pt-16 pb-20 sm:px-6 lg:px-10 lg:pt-24 lg:pb-28">
          <p className="animate-rise font-mono text-xs font-semibold tracking-[0.2em] text-volt uppercase">{t("pitch.eyebrow")}</p>
          <h1 className="text-mega animate-rise mt-6 max-w-6xl uppercase [animation-delay:80ms]">
            {t("pitch.title1")}
            <br />
            <span className="text-volt">{t("pitch.title2")}</span>
          </h1>
          <p className="animate-rise mt-8 max-w-xl text-lg leading-relaxed text-paper/70 [animation-delay:160ms]">
            {t("pitch.lead")}
          </p>
          <div className="animate-rise mt-10 flex flex-wrap gap-3 [animation-delay:220ms]">
            {cta("volt")}
            {!isAuthenticated && (
              <Button asChild variant="outline" size="xl" className="border-paper bg-transparent text-paper hover:bg-paper/10">
                <a href={config.studioUrl}>{t("pitch.haveAccount")}</a>
              </Button>
            )}
          </div>
        </div>
      </section>

      <Marquee className="border-b-2 border-border-strong bg-volt py-3 text-volt-ink" duration={34} reverse>
        {words.map((word) => (
          <span key={word} className="flex items-center gap-6 px-6 font-display text-2xl font-extrabold tracking-tight uppercase">
            {t(word)} <Star className="size-4" />
          </span>
        ))}
      </Marquee>

      <section className="mx-auto max-w-[90rem] px-4 py-20 sm:px-6 lg:px-10">
        <p className="label-micro">
          <span className="text-flare">01</span> — {t("pitch.kit")}
        </p>
        <h2 className="text-display mt-3 max-w-3xl text-4xl uppercase sm:text-6xl">{t("pitch.kitTitle")}</h2>
        <div className="mt-12 grid gap-px overflow-hidden rounded-lg border-2 border-border-strong bg-border-strong sm:grid-cols-2 lg:grid-cols-3">
          {features.map((feature, i) => (
            <article key={feature.title} className="group animate-rise bg-card p-6 transition-colors hover:bg-volt hover:text-volt-ink sm:p-8" style={{ animationDelay: `${i * 40}ms` }}>
              <feature.icon className="size-6" />
              <h3 className="mt-6 font-display text-2xl font-extrabold tracking-tight">{t(feature.title)}</h3>
              <p className="mt-2 text-sm leading-relaxed text-muted-foreground group-hover:text-volt-ink/75">{t(feature.body)}</p>
            </article>
          ))}
        </div>
      </section>

      <section className="border-y-2 border-border-strong bg-secondary/50">
        <div className="mx-auto max-w-[90rem] px-4 py-20 sm:px-6 lg:px-10">
          <p className="label-micro">
            <span className="text-flare">02</span> — {t("pitch.run")}
          </p>
          <h2 className="text-display mt-3 text-4xl uppercase sm:text-6xl">{t("pitch.runTitle")}</h2>
          <ol className="mt-12 grid gap-4 md:grid-cols-5">
            {flow.map((item, i) => (
              <li key={item.step} className="relative">
                <div className={cn("flex h-full flex-col rounded-lg border-2 border-border-strong p-5", i === flow.length - 1 ? "bg-volt text-volt-ink" : "bg-card")}>
                  <span className="font-mono text-xs font-bold tracking-widest">{String(i + 1).padStart(2, "0")}</span>
                  <span className="mt-6 font-display text-3xl font-extrabold tracking-tight uppercase">{t(item.step)}</span>
                  <span className={cn("mt-2 text-sm leading-relaxed", i === flow.length - 1 ? "text-volt-ink/75" : "text-muted-foreground")}>{t(item.detail)}</span>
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
            <span className="text-flare">03</span> — {t("pitch.door")}
          </p>
          <h2 className="text-display mt-3 text-4xl uppercase sm:text-6xl">{t("pitch.doorTitle")}</h2>
          <p className="mt-5 max-w-lg leading-relaxed text-muted-foreground">
            {t("pitch.doorDesc")}
          </p>
          <ul className="mt-8 space-y-3">
            {[
              [ShieldCheck, t("pitch.doorA")],
              [ScanLine, t("pitch.doorB")],
              [ImagePlus, t("pitch.doorC")]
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
                <span className="animate-stamp rounded-md border-[3px] border-volt px-4 py-1.5 font-display text-3xl font-extrabold tracking-tight text-volt uppercase">{t("pitch.admitted")}</span>
              </div>
            </div>
            <div className="perforation my-5 opacity-40" />
            <div className="flex items-center justify-between font-mono text-xs">
              <span className="text-paper/60">{t("pitch.gate")} · 21:04</span>
              <span className="text-volt">{t("pitch.inside", { count: "1,284" })}</span>
            </div>
          </div>
        </div>
      </section>

      <section className="px-4 sm:px-6 lg:px-10">
        <div className="mx-auto flex max-w-[90rem] flex-col items-start gap-8 rounded-md border-2 border-ink bg-volt p-8 text-volt-ink [--border-strong:var(--ink)] [--primary-foreground:var(--paper)] [--primary:var(--ink)] sm:p-12 lg:flex-row lg:items-end lg:justify-between lg:p-16">
          <h2 className="font-display text-5xl leading-[var(--leading-display)] font-extrabold tracking-[-0.035em] uppercase sm:text-7xl">
            {t("pitch.next1")}
            <br />
            {t("pitch.next2")}
          </h2>
          {cta("default")}
        </div>
      </section>
    </div>
  )
}
