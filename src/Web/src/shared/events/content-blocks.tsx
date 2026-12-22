import { useEffect, useState, type CSSProperties, type ReactNode } from "react"
import { Check, ChevronDown } from "lucide-react"

import { eventDisplayClass, OrnamentDivider, pageHeadlineClass, pageSurfaceClasses, type SurfaceClasses } from "./event-theme"
import type { ContentBlock, ContentBlockKind, ContentBlockStyle, ContentBlockTone, ContentItem, PageAppearanceFields } from "./types"
import { useI18n, type TranslationKey } from "@/shared/i18n"
import { safeHttpUrl } from "@/shared/lib/safe-url"
import { cn } from "@/shared/lib/utils"

/** The built-in sections: always on the page, the organizer only chooses where. */
const builtIn: ContentBlockKind[] = ["About", "Venue"]

export function newBlock(kind: ContentBlockKind, patch: Partial<ContentBlock> = {}): ContentBlock {
  return { kind, style: "Auto", tone: "Plain", isVisible: true, heading: null, body: null, items: [], ...patch }
}

/** Every page has its description and its venue, also when the organizer never arranged anything. */
export function withBuiltInBlocks(blocks: ContentBlock[]): ContentBlock[] {
  const result = [...blocks]
  if (!result.some((b) => b.kind === "About")) result.unshift(newBlock("About"))
  if (!result.some((b) => b.kind === "Venue")) result.push(newBlock("Venue"))
  return result
}

/** Entries worth showing: a question nobody answered yet is a note to the organizer, not to the visitor. */
export function publicItems(block: ContentBlock): ContentItem[] {
  return block.items.filter((i) => i.title.trim() && (block.kind !== "Faq" || i.detail?.trim()))
}

export function hasContent(block: ContentBlock): boolean {
  if (builtIn.includes(block.kind) || block.kind === "Countdown") return true
  if (block.kind === "Text") return Boolean(block.body?.trim())
  return publicItems(block).length > 0
}

/** The sections a visitor sees, in page order. */
export function visibleSections(blocks: ContentBlock[]): ContentBlock[] {
  return withBuiltInBlocks(blocks).filter((b) => b.isVisible && hasContent(b))
}

const defaultStyles: Record<ContentBlockKind, Exclude<ContentBlockStyle, "Auto">> = {
  About: "List",
  Venue: "List",
  Lineup: "Showcase",
  Schedule: "List",
  Speakers: "Cards",
  Sponsors: "Showcase",
  Faq: "List",
  EntryRules: "Cards",
  Highlights: "Cards",
  Numbers: "Showcase",
  Quotes: "Cards",
  Text: "List",
  Countdown: "Showcase"
}

// oklab, not oklch: between two near-greys oklch invents a hue (a pink band on a green page).
const mix = (a: string, share: number, b: string) => `color-mix(in oklab, ${a} ${share}%, ${b})`

/**
 * The band colours are computed one element further out: a custom property cannot swap with
 * another one on the same element without referring to itself.
 */
function bandSource(tone: ContentBlockTone): CSSProperties | undefined {
  if (tone === "Accent") return { "--band-bg": "var(--page-accent, var(--volt))", "--band-fg": "var(--page-accent-fg, var(--volt-ink))" } as CSSProperties
  if (tone === "Inverted") return { "--band-bg": "var(--foreground)", "--band-fg": "var(--background)" } as CSSProperties
  return undefined
}

function bandStyle(tone: ContentBlockTone): CSSProperties | undefined {
  if (tone !== "Accent" && tone !== "Inverted") return undefined
  const bg = "var(--band-bg)"
  const fg = "var(--band-fg)"
  return {
    "--background": bg,
    "--foreground": fg,
    "--card": mix(bg, 92, fg),
    "--card-foreground": fg,
    "--muted": mix(bg, 88, fg),
    // The accent is only guaranteed to be readable with its own ink, so small text there gets no lighter shade.
    "--muted-foreground": tone === "Accent" ? fg : mix(fg, 86, bg),
    "--border": mix(fg, 26, bg),
    "--border-strong": mix(fg, 88, bg),
    ...(tone === "Accent" ? { "--page-accent": fg, "--page-accent-fg": bg } : {})
  } as CSSProperties
}

/** One full-width section of the page on its own band of colour. */
export function SectionBand({ tone, id, children }: { tone: ContentBlockTone; id?: string; children: ReactNode }) {
  return (
    <div style={bandSource(tone)}>
      <div
        id={id}
        style={bandStyle(tone)}
        className={cn(
          "scroll-mt-24 text-foreground",
          tone === "Plain" ? "py-10" : "py-14 sm:py-16",
          tone === "Tinted" && "bg-muted/70",
          (tone === "Accent" || tone === "Inverted") && "bg-background"
        )}
      >
        <div className="mx-auto max-w-7xl px-4 sm:px-8">{children}</div>
      </div>
    </div>
  )
}

interface ViewProps {
  items: ContentItem[]
  surfaces: SurfaceClasses
  kind: ContentBlockKind
  display: string
}

function Picture({ url, alt = "", className }: { url: string | null; alt?: string; className?: string }) {
  const src = safeHttpUrl(url)
  return src ? <img src={src} alt={alt} loading="lazy" className={className} /> : null
}

/** Links on a page belong to the organizer: https only, no referrer, no endorsement for search engines. */
function ItemLink({ item, children, className }: { item: ContentItem; children: ReactNode; className?: string }) {
  const href = safeHttpUrl(item.linkUrl)
  if (!href?.startsWith("https://")) return <>{children}</>
  return (
    <a href={href} target="_blank" rel="noopener noreferrer nofollow ugc" className={cn("underline-offset-4 hover:underline", className)}>
      {children}
    </a>
  )
}

function Tag({ children }: { children: ReactNode }) {
  return (
    <span className="inline-block rounded-sm bg-[var(--page-accent,var(--volt))] px-2 py-0.5 font-mono text-[11px] font-semibold tracking-wider text-[var(--page-accent-fg,var(--volt-ink))] uppercase">
      {children}
    </span>
  )
}

function Cards({ items, surfaces, kind }: ViewProps) {
  const portrait = kind === "Lineup" || kind === "Speakers"
  return (
    <ul className={cn("grid gap-5", portrait ? "grid-cols-2 lg:grid-cols-4" : "sm:grid-cols-2 lg:grid-cols-3")}>
      {items.map((item, i) => (
        <li key={i} className={cn("flex min-w-0 flex-col overflow-hidden", surfaces.card)}>
          {item.imageUrl ? (
            <Picture
              url={item.imageUrl}
              alt={portrait ? item.title : ""}
              className={cn("w-full", portrait ? "aspect-[4/5] object-cover" : kind === "Sponsors" ? "h-28 bg-white object-contain p-4" : "aspect-[16/10] object-cover")}
            />
          ) : (
            portrait && (
              <span aria-hidden className="flex aspect-[4/5] items-center justify-center bg-muted font-display text-7xl font-extrabold opacity-40">
                {item.title.trim().charAt(0).toUpperCase()}
              </span>
            )
          )}
          <div className="flex flex-1 flex-col gap-1.5 p-4 sm:p-5">
            {item.label && (
              <span>
                <Tag>{item.label}</Tag>
              </span>
            )}
            <p className="flex gap-2 font-display text-lg leading-snug font-bold break-words">
              {kind === "EntryRules" && <Check aria-hidden className="mt-1 size-4 shrink-0" />}
              <span className="min-w-0">
                <ItemLink item={item}>{item.title}</ItemLink>
              </span>
            </p>
            {item.subtitle && <p className="text-sm font-medium text-muted-foreground">{item.subtitle}</p>}
            {item.detail && <p className="text-sm leading-relaxed whitespace-pre-line">{item.detail}</p>}
          </div>
        </li>
      ))}
    </ul>
  )
}

function Rows({ items, surfaces, kind }: ViewProps) {
  return (
    <ul className={surfaces.divider}>
      {items.map((item, i) => (
        <li key={i} className="grid gap-x-6 gap-y-1 border-b border-border py-5 sm:grid-cols-[9rem_minmax(0,1fr)]">
          <p className="font-mono text-sm font-semibold tracking-wide">{item.label ?? (kind === "Schedule" ? "" : String(i + 1).padStart(2, "0"))}</p>
          <div className="flex min-w-0 gap-4">
            <Picture url={item.imageUrl} className={cn("size-14 shrink-0 rounded-md", kind === "Sponsors" ? "bg-white object-contain p-1" : "object-cover")} />
            <div className="min-w-0">
              <p className="font-display text-xl leading-snug font-bold break-words">
                <ItemLink item={item}>{item.title}</ItemLink>
              </p>
              {item.subtitle && <p className="text-sm font-medium text-muted-foreground">{item.subtitle}</p>}
              {item.detail && <p className="mt-1.5 max-w-3xl leading-relaxed whitespace-pre-line">{item.detail}</p>}
            </div>
          </div>
        </li>
      ))}
    </ul>
  )
}

/** Large numbered rows: the loud version of a list. */
function Showcase({ items, display, surfaces }: ViewProps) {
  return (
    <ol className="space-y-10">
      {items.map((item, i) => (
        <li key={i} className={cn("grid items-center gap-6", item.imageUrl && "lg:grid-cols-2")}>
          <div className="min-w-0">
            <p aria-hidden={!item.label} className="font-mono text-sm font-semibold tracking-widest uppercase">
              {item.label ?? String(i + 1).padStart(2, "0")}
            </p>
            <p className={cn(display, "mt-2 text-4xl break-words sm:text-6xl")}>
              <ItemLink item={item}>{item.title}</ItemLink>
            </p>
            {item.subtitle && <p className="mt-2 text-lg font-medium text-muted-foreground">{item.subtitle}</p>}
            {item.detail && <p className="mt-3 max-w-2xl text-lg leading-relaxed whitespace-pre-line">{item.detail}</p>}
          </div>
          {item.imageUrl && (
            <Picture url={item.imageUrl} className={cn("aspect-[16/10] w-full object-cover", i % 2 === 1 && "lg:order-first", surfaces.card)} />
          )}
        </li>
      ))}
    </ol>
  )
}

/** The poster way to announce a line-up: names as type, headliners first and largest. */
function LineupShowcase({ items, display }: ViewProps) {
  const size = (i: number) =>
    i === 0 ? "text-[clamp(2.75rem,11vw,8.5rem)]" : i < 3 ? "text-[clamp(1.9rem,6vw,4.25rem)]" : "text-[clamp(1.25rem,3vw,2.1rem)]"
  return (
    <ul className="flex flex-wrap items-baseline justify-center gap-x-8 gap-y-3 text-center">
      {items.map((item, i) => (
        <li key={i} className={cn("max-w-full min-w-0", i === 0 && "w-full")}>
          <p className={cn(display, size(i), "break-words")}>
            <ItemLink item={item}>{item.title}</ItemLink>
          </p>
          {(item.subtitle || item.label) && (
            <p className="mt-1 font-mono text-xs tracking-wider text-muted-foreground uppercase">
              {[item.label, item.subtitle].filter(Boolean).join(" · ")}
            </p>
          )}
        </li>
      ))}
    </ul>
  )
}

/** A wall of logos, grouped by sponsorship level in the order the levels first appear. */
function SponsorWall({ items }: ViewProps) {
  const levels = [...new Set(items.map((i) => i.label ?? ""))]
  return (
    <div className="space-y-8">
      {levels.map((level) => (
        <div key={level}>
          {level && <p className="label-micro mb-4 text-center">{level}</p>}
          <ul className="flex flex-wrap items-center justify-center gap-4">
            {items
              .filter((i) => (i.label ?? "") === level)
              .map((item, i) => (
                <li key={i} className="flex min-h-24 min-w-40 items-center justify-center rounded-md border border-border bg-white px-6 py-4 text-center text-[#121210]">
                  <ItemLink item={item}>
                    {safeHttpUrl(item.imageUrl) ? (
                      <Picture url={item.imageUrl} alt={item.title} className="max-h-16 max-w-44 object-contain" />
                    ) : (
                      <span className="font-display text-xl font-extrabold">{item.title}</span>
                    )}
                  </ItemLink>
                </li>
              ))}
          </ul>
        </div>
      ))}
    </div>
  )
}

function FaqAccordion({ items, surfaces }: ViewProps) {
  return (
    <div className="mx-auto max-w-4xl space-y-3">
      {items.map((item, i) => (
        <details key={i} className={cn("group", surfaces.card)}>
          <summary className="flex cursor-pointer list-none items-center justify-between gap-4 p-5 font-display text-lg font-bold [&::-webkit-details-marker]:hidden">
            <span className="min-w-0 break-words">{item.title}</span>
            <ChevronDown aria-hidden className="size-5 shrink-0 transition-transform group-open:rotate-180 motion-reduce:transition-none" />
          </summary>
          <p className="px-5 pb-5 leading-relaxed whitespace-pre-line">{item.detail}</p>
        </details>
      ))}
    </div>
  )
}

function BigNumbers({ items, display }: ViewProps) {
  return (
    <dl className="flex flex-wrap justify-center gap-x-14 gap-y-10 text-center">
      {items.map((item, i) => (
        <div key={i} className="flex min-w-36 flex-col-reverse">
          <dt className="mt-2 text-sm font-medium text-muted-foreground">{[item.subtitle, item.detail].filter(Boolean).join(" · ")}</dt>
          <dd className={cn(display, "text-6xl sm:text-8xl")}>{item.title}</dd>
        </div>
      ))}
    </dl>
  )
}

function Quotes({ items, surfaces, display, large }: ViewProps & { large: boolean }) {
  return (
    <ul className={cn(large ? "space-y-14 text-center" : "grid gap-5 md:grid-cols-2")}>
      {items.map((item, i) => (
        <li key={i} className={large ? "mx-auto max-w-5xl" : cn("p-6", surfaces.card)}>
          <figure>
            <blockquote className={cn(large ? cn(display, "text-3xl sm:text-5xl") : "font-display text-xl leading-snug font-bold", "break-words")}>
              “{item.title}”
            </blockquote>
            {(item.subtitle || item.label) && (
              <figcaption className="mt-4 text-sm font-medium text-muted-foreground">— {[item.subtitle, item.label].filter(Boolean).join(", ")}</figcaption>
            )}
          </figure>
        </li>
      ))}
    </ul>
  )
}

function remaining(startAtUtc: string, now: number) {
  const seconds = Math.max(0, Math.floor((new Date(startAtUtc).getTime() - now) / 1000))
  return {
    seconds,
    parts: [
      { key: "days", value: Math.floor(seconds / 86_400) },
      { key: "hours", value: Math.floor(seconds / 3600) % 24 },
      { key: "minutes", value: Math.floor(seconds / 60) % 60 },
      { key: "seconds", value: seconds % 60 }
    ] as const
  }
}

function Countdown({ startAtUtc, display, surfaces, boxed }: { startAtUtc: string; display: string; surfaces: SurfaceClasses; boxed: boolean }) {
  const { t } = useI18n()
  const [now, setNow] = useState(() => Date.now())
  useEffect(() => {
    const timer = setInterval(() => setNow(Date.now()), 1000)
    return () => clearInterval(timer)
  }, [])

  const { seconds, parts } = remaining(startAtUtc, now)
  if (seconds === 0) return <p className={cn(display, "text-center text-5xl")}>{t("eventBlocks.started")}</p>

  return (
    <div role="timer" className="flex flex-wrap justify-center gap-4 sm:gap-8">
      {parts.map((part) => (
        <div key={part.key} className={cn("min-w-20 text-center sm:min-w-32", boxed && cn("p-4", surfaces.card))}>
          <p className={cn(display, "text-5xl tabular-nums sm:text-8xl")}>{String(part.value).padStart(2, "0")}</p>
          <p className="mt-1 font-mono text-xs tracking-wider text-muted-foreground uppercase">{t(`eventBlocks.${part.key}`)}</p>
        </div>
      ))}
    </div>
  )
}

function BlockContent({ block, startAtUtc, surfaces, display }: { block: ContentBlock; startAtUtc: string; surfaces: SurfaceClasses; display: string }) {
  const style = block.style === "Auto" ? defaultStyles[block.kind] : block.style
  const props: ViewProps = { items: publicItems(block), surfaces, kind: block.kind, display }

  if (block.kind === "Countdown") return <Countdown startAtUtc={startAtUtc} display={display} surfaces={surfaces} boxed={style === "Cards"} />
  if (block.kind === "Quotes") return <Quotes {...props} large={style === "Showcase"} />
  if (style === "Cards") return <Cards {...props} />
  if (style === "List") return block.kind === "Faq" ? <FaqAccordion {...props} /> : <Rows {...props} />
  if (block.kind === "Lineup") return <LineupShowcase {...props} />
  if (block.kind === "Sponsors") return <SponsorWall {...props} />
  if (block.kind === "Numbers") return <BigNumbers {...props} />
  return <Showcase {...props} />
}

type SectionPage = Pick<PageAppearanceFields, "surfaceStyle" | "cornerStyle" | "ornamentStyle" | "headlineStyle"> & { startAtUtc: string }

/** The organizer's sections in their order, with the page's own description and venue in between. */
export function ContentSections({
  blocks,
  page,
  about,
  venue
}: {
  blocks: ContentBlock[]
  page: SectionPage
  about: ReactNode
  venue: ReactNode
}) {
  const { t } = useI18n()
  const surfaces = pageSurfaceClasses(page.surfaceStyle, page.cornerStyle)
  const display = cn(eventDisplayClass, pageHeadlineClass(page.headlineStyle))

  return visibleSections(blocks).map((block, i) => {
    if (block.kind === "About" || block.kind === "Venue") {
      return (
        <SectionBand key={block.kind} tone={block.tone} id={block.kind === "Venue" ? "venue" : undefined}>
          {block.kind === "About" ? about : venue}
        </SectionBand>
      )
    }

    const style = block.style === "Auto" ? defaultStyles[block.kind] : block.style
    const centered = style === "Showcase" && ["Lineup", "Sponsors", "Numbers", "Quotes", "Countdown"].includes(block.kind)
    const heading = block.heading ?? (block.kind === "Text" ? null : t(`eventBlocks.kinds.${block.kind}` as TranslationKey))

    if (block.kind === "Text") {
      return (
        <SectionBand key={i} tone={block.tone}>
          <section className={cn(style === "List" && heading && "grid gap-6 lg:grid-cols-[minmax(0,1fr)_minmax(0,1.6fr)]", style === "Cards" && cn("p-6 sm:p-10", surfaces.card))}>
            {heading && <h2 className={cn(display, "text-4xl break-words sm:text-5xl")}>{heading}</h2>}
            <p className={cn("whitespace-pre-line", style === "Showcase" ? "mt-6 text-2xl leading-snug font-medium sm:text-4xl" : "text-[17px] leading-relaxed", style === "Cards" && "mt-5")}>
              {block.body}
            </p>
          </section>
        </SectionBand>
      )
    }

    return (
      <SectionBand key={i} tone={block.tone}>
        <section>
          <div className={cn(centered && "text-center")}>
            <h2 className={cn(display, "text-4xl break-words sm:text-5xl")}>{heading}</h2>
            {block.body && <p className={cn("mt-4 max-w-3xl text-[17px] leading-relaxed whitespace-pre-line text-muted-foreground", centered && "mx-auto")}>{block.body}</p>}
          </div>
          <OrnamentDivider ornament={page.ornamentStyle} />
          <BlockContent block={block} startAtUtc={page.startAtUtc} surfaces={surfaces} display={display} />
        </section>
      </SectionBand>
    )
  })
}
