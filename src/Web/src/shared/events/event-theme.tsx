import type { CSSProperties } from "react"

import type {
  PageAppearanceFields,
  PageCornerStyle,
  PageHeadlineStyle,
  PageOrnamentStyle,
  PageSurfaceStyle,
  PageTexture,
  PageTypeface
} from "./types"
import { resolvePagePalette } from "./theme-palette"
import { translate } from "@/shared/i18n"
import { cn } from "@/shared/lib/utils"

interface TypefaceSpec {
  family: string
  bodyFamily?: string
  stretch?: string
  weight: number
  tracking: string
  lineHeight?: string
}

const typefaces: Record<PageTypeface, TypefaceSpec> = {
  Grotesk: {
    family: `"Bricolage Grotesque Variable", var(--font-sans)`,
    weight: 800,
    tracking: "-0.04em",
    lineHeight: "0.98"
  },
  Condensed: {
    family: `"Oswald Variable", "Bricolage Grotesque Variable", var(--font-sans)`,
    weight: 700,
    tracking: "-0.015em",
    lineHeight: "0.96"
  },
  Serif: {
    family: `"Playfair Display Variable", ui-serif, Georgia, serif`,
    bodyFamily: `"Geist Variable", ui-sans-serif, system-ui, sans-serif`,
    weight: 600,
    tracking: "-0.02em",
    lineHeight: "1.02"
  },
  Mono: {
    family: `"JetBrains Mono Variable", var(--font-mono)`,
    weight: 700,
    tracking: "-0.04em",
    lineHeight: "1.0"
  },
  Imperial: {
    family: `"Cormorant Garamond Variable", ui-serif, Georgia, serif`,
    bodyFamily: `"Cormorant Garamond Variable", "Geist Variable", serif`,
    weight: 600,
    tracking: "-0.01em",
    lineHeight: "1.0"
  },
  Editorial: {
    family: `"Fraunces Variable", ui-serif, Georgia, serif`,
    weight: 700,
    tracking: "-0.03em",
    lineHeight: "1.0"
  },
  AvantGarde: {
    family: `"Unbounded Variable", var(--font-sans)`,
    weight: 700,
    tracking: "-0.035em",
    lineHeight: "0.98"
  },
  Kinetic: {
    family: `"Space Grotesk Variable", var(--font-sans)`,
    weight: 700,
    tracking: "-0.045em",
    lineHeight: "0.98"
  }
}

const cornerRadiusMap: Record<PageCornerStyle, string> = {
  Rounded: "0.5rem",
  Sharp: "0px",
  Soft: "1.15rem",
  Arch: "0.75rem"
}

/**
 * Turns the organizer's page design into scoped CSS variables for the active theme mode (Light or Dark),
 * ensuring every surface, border, and accent stays legible and true to the chosen aesthetic.
 */
export function pageThemeStyle(
  design: Pick<
    PageAppearanceFields,
    | "typeface"
    | "cornerStyle"
    | "accentColor"
    | "backgroundColor"
    | "foregroundColor"
    | "darkAccentColor"
    | "darkBackgroundColor"
    | "darkForegroundColor"
  >,
  resolvedTheme: "light" | "dark" = "dark"
): CSSProperties {
  const face = typefaces[design.typeface] ?? typefaces.Grotesk
  const style: Record<string, string> = {
    "--font-display": face.family,
    "--display-stretch": face.stretch ?? "100%",
    "--display-weight": String(face.weight),
    "--display-tracking": face.tracking,
    "--display-leading": face.lineHeight ?? "0.9",
    "--radius": cornerRadiusMap[design.cornerStyle ?? "Rounded"] ?? "0.5rem"
  }

  if (face.bodyFamily) {
    style["--font-body"] = face.bodyFamily
  }

  const palette = resolvePagePalette(design, resolvedTheme)

  if (palette.hasCustomPalette && palette.backgroundColor && palette.foregroundColor) {
    const bg = palette.backgroundColor
    const fg = palette.foregroundColor
    Object.assign(style, {
      "--background": bg,
      "--foreground": fg,
      "--card": `color-mix(in oklab, ${bg} 92%, ${fg})`,
      "--card-foreground": fg,
      "--popover": `color-mix(in oklab, ${bg} 95%, ${fg})`,
      "--popover-foreground": fg,
      "--muted": `color-mix(in oklab, ${bg} 88%, ${fg})`,
      "--muted-foreground": `color-mix(in oklab, ${fg} 72%, ${bg})`,
      "--secondary": `color-mix(in oklab, ${bg} 85%, ${fg})`,
      "--secondary-foreground": fg,
      "--border": `color-mix(in oklab, ${fg} 20%, ${bg})`,
      "--border-strong": `color-mix(in oklab, ${fg} 86%, ${bg})`,
      "--input": `color-mix(in oklab, ${fg} 25%, ${bg})`,
      "--primary": palette.accentColor ?? fg,
      "--primary-foreground": palette.accentForegroundColor ?? bg
    })
  }

  if (palette.accentColor) {
    style["--event-accent"] = palette.accentColor
    style["--page-accent"] = palette.accentColor
    style["--page-accent-fg"] = palette.accentForegroundColor ?? "#121210"
    style["--ring"] = palette.accentColor
  }

  return style as CSSProperties
}

/** Backwards-compatible alias for event detail pages. */
export const eventThemeStyle = pageThemeStyle

/** Display headline in the page's typeface and leading. */
export const eventDisplayClass =
  "ev-custom-display [font-family:var(--font-display)] [font-stretch:var(--display-stretch)] [font-weight:var(--display-weight)] [letter-spacing:var(--display-tracking)] [line-height:var(--display-leading,0.98)] text-balance"

export function pageHeadlineClass(headlineStyle: PageHeadlineStyle = "Uppercase"): string {
  switch (headlineStyle) {
    case "TitleCase":
      return "normal-case"
    case "Italic":
      return "normal-case italic"
    default:
      return "uppercase"
  }
}

export interface SurfaceClasses {
  card: string
  heroFrame: string
  pill: string
  cta: string
  divider: string
}

export function pageSurfaceClasses(
  surface: PageSurfaceStyle = "Poster",
  corner: PageCornerStyle = "Rounded"
): SurfaceClasses {
  const radiusClass =
    corner === "Sharp"
      ? "rounded-none"
      : corner === "Soft"
        ? "rounded-2xl"
        : corner === "Arch"
          ? "rounded-xl"
          : "rounded-lg"

  const heroRadiusClass =
    corner === "Sharp"
      ? "rounded-none"
      : corner === "Soft"
        ? "rounded-3xl"
        : corner === "Arch"
          ? "rounded-t-[999px] rounded-b-lg"
          : "rounded-lg"

  switch (surface) {
    case "Classic":
      return {
        card: cn(radiusClass, "border border-border-strong/55 bg-card/90 ring-1 ring-border-strong/15 ring-offset-4 ring-offset-background shadow-sm"),
        heroFrame: cn(heroRadiusClass, "border border-border-strong/65 ring-1 ring-border-strong/20 ring-offset-4 ring-offset-background"),
        pill: "rounded-full border border-border-strong/60 px-3 py-1 font-mono text-[11px] tracking-[0.18em] uppercase",
        cta: cn(radiusClass, "border border-border-strong bg-[var(--page-accent,var(--volt))] text-[var(--page-accent-fg,var(--volt-ink))] shadow-sm hover:opacity-90"),
        divider: "border-t border-border-strong/40"
      }
    case "Gallery":
      return {
        card: cn(radiusClass, "border border-border bg-card shadow-sm"),
        heroFrame: cn(heroRadiusClass, "border border-border bg-card p-2 sm:p-3 shadow-sm"),
        pill: "rounded-full border border-border px-3 py-1 font-mono text-[11px] tracking-[0.14em] uppercase",
        cta: cn(radiusClass, "border border-border-strong bg-[var(--page-accent,var(--primary))] text-[var(--page-accent-fg,var(--primary-foreground))] hover:opacity-90"),
        divider: "border-t border-border"
      }
    case "Glass":
      return {
        card: cn(radiusClass, "border border-foreground/18 bg-card/65 backdrop-blur-md shadow-[0_12px_36px_-12px_rgba(0,0,0,0.35)]"),
        heroFrame: cn(heroRadiusClass, "border border-foreground/20 bg-card/50 backdrop-blur-md shadow-[0_18px_50px_-15px_rgba(0,0,0,0.4)]"),
        pill: "rounded-full border border-foreground/25 bg-card/60 backdrop-blur-sm px-3 py-1 font-mono text-[11px] tracking-[0.16em] uppercase",
        cta: cn(radiusClass, "border border-foreground/25 bg-[var(--page-accent,var(--volt))] text-[var(--page-accent-fg,var(--volt-ink))] shadow-md hover:brightness-105"),
        divider: "border-t border-foreground/15"
      }
    case "Brutal":
      return {
        card: "rounded-none border-[3px] border-border-strong bg-card shadow-[5px_5px_0_0_var(--border-strong)]",
        heroFrame: "rounded-none border-[3px] border-border-strong shadow-[8px_8px_0_0_var(--page-accent,var(--border-strong))]",
        pill: "rounded-none border-2 border-border-strong bg-background px-2.5 py-0.5 font-mono text-[11px] font-bold tracking-widest uppercase shadow-[2px_2px_0_0_var(--border-strong)]",
        cta: "rounded-none border-[3px] border-border-strong bg-[var(--page-accent,var(--volt))] text-[var(--page-accent-fg,var(--volt-ink))] shadow-[4px_4px_0_0_var(--border-strong)] hover:translate-x-[-1px] hover:translate-y-[-1px] hover:shadow-[6px_6px_0_0_var(--border-strong)]",
        divider: "border-t-[3px] border-border-strong"
      }
    default:
      return {
        card: cn(radiusClass, "border-2 border-border-strong bg-card"),
        heroFrame: cn(heroRadiusClass, "border-2 border-border-strong shadow-hard"),
        pill: "rounded-full border-2 border-border-strong px-3 py-1 font-mono text-[11px] font-semibold tracking-widest uppercase",
        cta: cn(radiusClass, "border-2 border-border-strong bg-[var(--page-accent,var(--volt))] text-[var(--page-accent-fg,var(--volt-ink))] shadow-[3px_3px_0_0_var(--border-strong)] hover:shadow-[5px_5px_0_0_var(--border-strong)]"),
        divider: "border-t-2 border-border-strong"
      }
  }
}

export function TextureOverlay({ texture, className }: { texture: PageTexture; className?: string }) {
  if (texture === "None") return null

  const style: CSSProperties | undefined =
    texture === "Halftone"
      ? {
          backgroundImage: "radial-gradient(color-mix(in oklch, var(--foreground) 22%, transparent) 1.2px, transparent 1.6px)",
          backgroundSize: "9px 9px",
          maskImage: "linear-gradient(160deg, black 15%, transparent 78%)"
        }
      : texture === "Grid"
        ? {
            backgroundImage:
              "linear-gradient(color-mix(in oklch, var(--foreground) 10%, transparent) 1px, transparent 1px), linear-gradient(90deg, color-mix(in oklch, var(--foreground) 10%, transparent) 1px, transparent 1px)",
            backgroundSize: "44px 44px"
          }
        : texture === "Paper"
          ? {
              backgroundImage:
                "repeating-linear-gradient(0deg, color-mix(in oklch, var(--foreground) 3.5%, transparent) 0 1px, transparent 1px 28px), radial-gradient(color-mix(in oklch, var(--foreground) 6%, transparent) 0.7px, transparent 1px)",
              backgroundSize: "100% 28px, 14px 14px"
            }
          : texture === "ArtDeco"
            ? {
                backgroundImage:
                  "repeating-linear-gradient(45deg, color-mix(in oklch, var(--page-accent, var(--foreground)) 11%, transparent) 0 1px, transparent 1px 26px), repeating-linear-gradient(-45deg, color-mix(in oklch, var(--page-accent, var(--foreground)) 11%, transparent) 0 1px, transparent 1px 26px)",
                maskImage: "radial-gradient(ellipse at 50% 20%, black 20%, transparent 82%)"
              }
            : texture === "Aurora"
              ? {
                  backgroundImage:
                    "radial-gradient(60% 45% at 15% 10%, color-mix(in oklch, var(--page-accent, var(--volt)) 22%, transparent), transparent 70%), radial-gradient(50% 40% at 88% 22%, color-mix(in oklch, var(--foreground) 10%, transparent), transparent 72%)"
                }
              : texture === "Scanlines"
                ? {
                    backgroundImage:
                      "repeating-linear-gradient(to bottom, color-mix(in oklch, var(--foreground) 9%, transparent) 0 1px, transparent 1px 4px)"
                  }
                : undefined

  return (
    <div
      aria-hidden
      className={cn("pointer-events-none absolute inset-0", texture === "Grain" && "grain opacity-50", className)}
      style={style}
    />
  )
}

export function OrnamentCorners({ ornament, className }: { ornament: PageOrnamentStyle; className?: string }) {
  if (ornament === "None") return null

  if (ornament === "Stamp") {
    return (
      <div
        aria-hidden
        className={cn(
          "pointer-events-none absolute top-4 right-4 z-10 rotate-6 border-2 border-current px-2.5 py-0.5 font-mono text-[10px] font-bold tracking-[0.24em] uppercase opacity-75 select-none",
          className
        )}
        style={{ color: "var(--page-accent, var(--foreground))" }}
      >
        {translate("eventDetail.stamp")}
      </div>
    )
  }

  const paths: Record<Exclude<PageOrnamentStyle, "None" | "Stamp">, string> = {
    Filigree: "M2 24 C2 10 10 2 24 2 M2 14 C8 14 14 8 14 2 M6 6 L10 10",
    Botanical: "M3 25 C3 12 12 3 25 3 M6 19 C11 19 14 15 14 10 C9 10 6 13 6 19 Z M14 11 C19 11 22 7 22 3",
    Geometric: "M2 26 L2 2 L26 2 M7 26 L7 7 L26 7 M2 14 L14 2"
  }

  const d = paths[ornament]
  const cornerCls = "pointer-events-none absolute size-7 opacity-60"

  return (
    <div aria-hidden className={cn("pointer-events-none absolute inset-0", className)} style={{ color: "var(--page-accent, var(--foreground))" }}>
      <svg viewBox="0 0 28 28" fill="none" stroke="currentColor" strokeWidth="1.5" className={cn(cornerCls, "top-3 left-3")}>
        <path d={d} />
      </svg>
      <svg viewBox="0 0 28 28" fill="none" stroke="currentColor" strokeWidth="1.5" className={cn(cornerCls, "top-3 right-3 scale-x-[-1]")}>
        <path d={d} />
      </svg>
      <svg viewBox="0 0 28 28" fill="none" stroke="currentColor" strokeWidth="1.5" className={cn(cornerCls, "bottom-3 left-3 scale-y-[-1]")}>
        <path d={d} />
      </svg>
      <svg viewBox="0 0 28 28" fill="none" stroke="currentColor" strokeWidth="1.5" className={cn(cornerCls, "bottom-3 right-3 scale-[-1]")}>
        <path d={d} />
      </svg>
    </div>
  )
}

export function OrnamentDivider({ ornament, className }: { ornament: PageOrnamentStyle; className?: string }) {
  if (ornament === "None") {
    return <div aria-hidden className={cn("my-6 h-px w-full bg-border", className)} />
  }

  return (
    <div aria-hidden className={cn("my-6 flex items-center gap-3 opacity-70", className)} style={{ color: "var(--page-accent, var(--foreground))" }}>
      <span className="h-px flex-1 bg-current opacity-30" />
      {ornament === "Filigree" && (
        <svg viewBox="0 0 36 14" fill="none" stroke="currentColor" strokeWidth="1.4" className="h-3.5 w-9 shrink-0">
          <path d="M2 7 C8 1, 14 1, 18 7 C22 13, 28 13, 34 7 M14 7 L18 3 L22 7 L18 11 Z" />
        </svg>
      )}
      {ornament === "Botanical" && (
        <svg viewBox="0 0 32 14" fill="none" stroke="currentColor" strokeWidth="1.4" className="h-3.5 w-8 shrink-0">
          <path d="M2 7 H30 M16 7 C13 2, 8 2, 6 7 M16 7 C19 12, 24 12, 26 7 M16 3 L16 11" />
        </svg>
      )}
      {ornament === "Geometric" && (
        <svg viewBox="0 0 28 14" fill="none" stroke="currentColor" strokeWidth="1.5" className="h-3.5 w-7 shrink-0">
          <path d="M4 7 L10 2 L16 7 L10 12 Z M12 7 L18 2 L24 7 L18 12 Z" />
        </svg>
      )}
      {ornament === "Stamp" && <span className="font-mono text-[10px] font-bold tracking-[0.28em] uppercase">///</span>}
      <span className="h-px flex-1 bg-current opacity-30" />
    </div>
  )
}
