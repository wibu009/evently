import type { CSSProperties } from "react"

import type { EventDetail, PageTexture, PageTypeface } from "./types"
import { cn } from "@/shared/lib/utils"

const typefaces: Record<PageTypeface, { family: string; stretch?: string; weight: number; tracking: string }> = {
  Grotesk: { family: `"Bricolage Grotesque Variable", var(--font-sans)`, weight: 800, tracking: "-0.04em" },
  // Bricolage has a width axis: the same family, condensed, for festival-poster headlines.
  Condensed: { family: `"Bricolage Grotesque Variable", var(--font-sans)`, stretch: "75%", weight: 800, tracking: "-0.02em" },
  Serif: { family: `ui-serif, "Iowan Old Style", "Palatino Linotype", Palatino, Georgia, serif`, weight: 600, tracking: "-0.02em" },
  Mono: { family: `"JetBrains Mono Variable", var(--font-mono)`, weight: 700, tracking: "-0.04em" }
}

/**
 * Turns the organizer's page design into CSS variables scoped to the event page, so every
 * existing utility (cards, borders, muted text, display type) follows the event's palette.
 * The server already guarantees the palette has WCAG AA contrast.
 */
export function eventThemeStyle(event: EventDetail): CSSProperties {
  const face = typefaces[event.typeface] ?? typefaces.Grotesk
  const style: Record<string, string> = {
    "--font-display": face.family,
    "--display-stretch": face.stretch ?? "100%",
    "--display-weight": String(face.weight),
    "--display-tracking": face.tracking
  }

  if (event.backgroundColor && event.foregroundColor) {
    const bg = event.backgroundColor
    const fg = event.foregroundColor
    Object.assign(style, {
      "--background": bg,
      "--foreground": fg,
      "--card": `color-mix(in oklch, ${bg} 90%, ${fg})`,
      "--card-foreground": fg,
      "--popover": `color-mix(in oklch, ${bg} 94%, ${fg})`,
      "--popover-foreground": fg,
      "--muted": `color-mix(in oklch, ${bg} 88%, ${fg})`,
      "--muted-foreground": `color-mix(in oklch, ${fg} 72%, ${bg})`,
      "--secondary": `color-mix(in oklch, ${bg} 86%, ${fg})`,
      "--secondary-foreground": fg,
      "--border": `color-mix(in oklch, ${fg} 22%, ${bg})`,
      "--border-strong": fg,
      "--input": `color-mix(in oklch, ${fg} 25%, ${bg})`
    })
  }

  if (event.accentColor) {
    style["--event-accent"] = event.accentColor
  }

  return style as CSSProperties
}

/** Display headline in the event's typeface. */
export const eventDisplayClass =
  "[font-family:var(--font-display)] [font-stretch:var(--display-stretch)] [font-weight:var(--display-weight)] [letter-spacing:var(--display-tracking)] leading-[0.9] text-balance"

export function TextureOverlay({ texture, className }: { texture: PageTexture; className?: string }) {
  if (texture === "None") return null

  return (
    <div
      aria-hidden
      className={cn("pointer-events-none absolute inset-0", texture === "Grain" && "grain opacity-50", className)}
      style={
        texture === "Halftone"
          ? {
              backgroundImage: "radial-gradient(color-mix(in oklch, var(--foreground) 22%, transparent) 1.2px, transparent 1.6px)",
              backgroundSize: "9px 9px",
              maskImage: "linear-gradient(160deg, black 10%, transparent 70%)"
            }
          : texture === "Grid"
            ? {
                backgroundImage:
                  "linear-gradient(color-mix(in oklch, var(--foreground) 10%, transparent) 1px, transparent 1px), linear-gradient(90deg, color-mix(in oklch, var(--foreground) 10%, transparent) 1px, transparent 1px)",
                backgroundSize: "44px 44px"
              }
            : undefined
      }
    />
  )
}
