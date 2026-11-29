import type { PageLayout, PageTexture, PageTypeface } from "@/features/catalog"

export interface DesignState {
  layout: PageLayout
  typeface: PageTypeface
  texture: PageTexture
  accentColor: string
  backgroundColor: string
  foregroundColor: string
  usePalette: boolean
  tagline: string
  heroBannerUrl: string
}

export interface Template {
  id: string
  name: string
  mood: string
  design: Omit<DesignState, "tagline" | "heroBannerUrl">
}

/** Starting points. Every field stays editable afterwards — a template is just a fast first draft. */
export const templates: Template[] = [
  {
    id: "rave",
    name: "Warehouse rave",
    mood: "Volt on black, condensed type, grain",
    design: { layout: "Cinematic", typeface: "Condensed", texture: "Grain", accentColor: "#d7ff3c", backgroundColor: "#121210", foregroundColor: "#f4efe4", usePalette: true }
  },
  {
    id: "gallery",
    name: "Gallery opening",
    mood: "Paper white, serif, editorial grid",
    design: { layout: "Editorial", typeface: "Serif", texture: "None", accentColor: "#ff5a36", backgroundColor: "#f6f1e7", foregroundColor: "#1c1b18", usePalette: true }
  },
  {
    id: "festival",
    name: "Summer festival",
    mood: "Sun-bleached orange, big grotesk, halftone",
    design: { layout: "Poster", typeface: "Grotesk", texture: "Halftone", accentColor: "#ffb321", backgroundColor: "#ff6a3d", foregroundColor: "#160f0a", usePalette: true }
  },
  {
    id: "jazz",
    name: "Late-night jazz",
    mood: "Deep navy, serif, split hero",
    design: { layout: "Split", typeface: "Serif", texture: "Grain", accentColor: "#ff8fd1", backgroundColor: "#172045", foregroundColor: "#f2ecdf", usePalette: true }
  },
  {
    id: "conference",
    name: "Tech conference",
    mood: "Clean light grid, mono details",
    design: { layout: "Editorial", typeface: "Mono", texture: "Grid", accentColor: "#7aa7ff", backgroundColor: "#f3f5f8", foregroundColor: "#0e1420", usePalette: true }
  },
  {
    id: "brand",
    name: "Evently default",
    mood: "Our poster look, no custom palette",
    design: { layout: "Poster", typeface: "Grotesk", texture: "Grain", accentColor: "#d7ff3c", backgroundColor: "#f4efe4", foregroundColor: "#121210", usePalette: false }
  }
]

function channel(value: number): number {
  const c = value / 255
  return c <= 0.03928 ? c / 12.92 : ((c + 0.055) / 1.055) ** 2.4
}

function luminance(hex: string): number | null {
  const m = /^#?([0-9a-f]{6})$/i.exec(hex.trim())
  if (!m) return null
  const n = Number.parseInt(m[1], 16)
  return 0.2126 * channel((n >> 16) & 255) + 0.7152 * channel((n >> 8) & 255) + 0.0722 * channel(n & 255)
}

/** WCAG 2.x contrast ratio; the API refuses palettes below 4.5 (AA for body text). */
export function contrastRatio(a: string, b: string): number | null {
  const la = luminance(a)
  const lb = luminance(b)
  if (la === null || lb === null) return null
  const [hi, lo] = la > lb ? [la, lb] : [lb, la]
  return (hi + 0.05) / (lo + 0.05)
}

export const isHex = (value: string) => /^#[0-9a-f]{6}$/i.test(value)
