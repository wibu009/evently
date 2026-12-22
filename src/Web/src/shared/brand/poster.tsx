import { useState } from "react"

import { cityOf, dateParts, isHex, paletteFor, type PosterPalette } from "@/shared/events"
import { safeHttpUrl } from "@/shared/lib/safe-url"
import { cn } from "@/shared/lib/utils"
function Pattern({ palette }: { palette: PosterPalette }) {
  const { accent, fg } = palette

  switch (palette.pattern) {
    case "rings":
      return (
        <svg viewBox="0 0 200 200" className="absolute -right-16 -bottom-16 h-[115%] opacity-90" aria-hidden>
          {[90, 72, 54, 36, 18].map((r, i) => (
            <circle key={r} cx="100" cy="100" r={r} fill="none" stroke={i % 2 ? fg : accent} strokeWidth="9" />
          ))}
        </svg>
      )
    case "stripes":
      return (
        <svg viewBox="0 0 200 200" preserveAspectRatio="none" className="absolute inset-0 h-full w-full opacity-25" aria-hidden>
          {Array.from({ length: 14 }).map((_, i) => (
            <rect key={i} x={i * 30 - 100} y="-50" width="12" height="320" fill={fg} transform="rotate(28 100 100)" />
          ))}
        </svg>
      )
    case "grid":
      return (
        <div
          aria-hidden
          className="absolute inset-0 opacity-40"
          style={{
            backgroundImage: `linear-gradient(${accent} 1.5px, transparent 1.5px), linear-gradient(90deg, ${accent} 1.5px, transparent 1.5px)`,
            backgroundSize: "26px 26px",
            maskImage: "linear-gradient(to top left, black, transparent 75%)"
          }}
        />
      )
    case "sun":
      return (
        <svg viewBox="0 0 200 200" className="absolute -top-10 -right-10 h-[95%] opacity-95" aria-hidden>
          <circle cx="110" cy="90" r="58" fill={accent} />
          {Array.from({ length: 6 }).map((_, i) => (
            <rect key={i} x="40" y={100 + i * 12} width="140" height={5 + i} fill={palette.bg} />
          ))}
        </svg>
      )
    case "waves":
      return (
        <svg viewBox="0 0 200 120" preserveAspectRatio="none" className="absolute inset-x-0 bottom-0 h-3/4 w-full" aria-hidden>
          {[0, 1, 2, 3].map((i) => (
            <path
              key={i}
              d={`M0 ${40 + i * 18} Q 25 ${25 + i * 18} 50 ${40 + i * 18} T 100 ${40 + i * 18} T 150 ${40 + i * 18} T 200 ${40 + i * 18}`}
              fill="none"
              stroke={i % 2 ? fg : accent}
              strokeWidth="6"
            />
          ))}
        </svg>
      )
    case "dots":
      return (
        <div
          aria-hidden
          className="absolute inset-0 opacity-35"
          style={{
            backgroundImage: `radial-gradient(${accent} 3px, transparent 3.5px)`,
            backgroundSize: "18px 18px",
            maskImage: "radial-gradient(circle at 80% 20%, black, transparent 70%)"
          }}
        />
      )
  }
}

export interface PosterEvent {
  id: string
  title: string
  location: string
  startAtUtc: string
  coverImageUrl?: string | null
  accentColor?: string | null
}

/**
 * Event artwork. Uses the event's own image when it has one; otherwise sets a
 * typographic gig poster from the title, date and city so every event has a
 * distinct, recognisable cover.
 */
export function EventPoster({
  event,
  className,
  size = "md",
  showMeta = true,
  showTitle = true
}: {
  event: PosterEvent
  className?: string
  size?: "sm" | "md" | "lg"
  showMeta?: boolean
  showTitle?: boolean
}) {
  const [failedUrl, setFailedUrl] = useState<string | null>(null)
  const base = paletteFor(event.id)
  const safeAccent = isHex(event.accentColor) ? event.accentColor : null
  const palette = safeAccent ? { ...base, bg: safeAccent } : base
  const parts = dateParts(event.startAtUtc)
  const safeCover = safeHttpUrl(event.coverImageUrl)
  const image = safeCover && failedUrl !== safeCover ? safeCover : null

  return (
    <div className={cn("relative isolate overflow-hidden", className)} style={{ background: palette.bg, color: palette.fg }}>
      {image ? (
        <>
          <img
            src={image}
            alt=""
            loading="lazy"
            onError={() => setFailedUrl(image)}
            className="absolute inset-0 h-full w-full object-cover transition-transform duration-700 group-hover:scale-[1.04]"
          />
          <div className="absolute inset-0 bg-gradient-to-t from-black/75 via-black/10 to-black/20" />
        </>
      ) : (
        <div className={cn("absolute inset-0", showMeta && showTitle && size !== "sm" && "opacity-55")}>
          <Pattern palette={palette} />
        </div>
      )}
      <div className="grain pointer-events-none absolute inset-0 opacity-40" aria-hidden />

      {showMeta && (
        <div
          className={cn("relative flex h-full flex-col justify-between", size === "sm" ? "p-3" : size === "lg" ? "p-6 sm:p-8" : "p-4")}
          style={image ? { color: "#fff" } : undefined}
        >
          {/* Long venue names ("Kottbusser Tor (meeting point)") used to wrap into the date; narrow thumbnails stack the two. */}
          <div
            className={cn(
              "flex min-w-0 font-mono text-[10px] font-semibold tracking-[0.18em] uppercase",
              size === "sm" ? "flex-col gap-0.5" : "items-start justify-between gap-3"
            )}
          >
            <span className="min-w-0 truncate">{cityOf(event.location)}</span>
            <span className="shrink-0 whitespace-nowrap">
              {parts.weekday} {parts.time}
            </span>
          </div>
          {showTitle && (
            <p
              className={cn(
                "font-display leading-[var(--leading-poster)] font-extrabold tracking-[-0.035em] uppercase",
                size === "sm" ? "text-lg" : size === "lg" ? "text-5xl sm:text-7xl" : "text-[1.65rem]"
              )}
            >
              {event.title}
            </p>
          )}
        </div>
      )}
    </div>
  )
}
