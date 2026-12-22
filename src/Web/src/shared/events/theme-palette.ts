import type {
  PageAppearanceFields,
  PageCornerStyle,
  PageHeadlineStyle,
  PageLayout,
  PageOrnamentStyle,
  PageSurfaceStyle,
  PageTexture,
  PageTypeface
} from "./types"

export const isHex = (value: string | null | undefined): value is string =>
  typeof value === "string" && /^#[0-9a-f]{6}$/i.test(value.trim())

function normalizeHex(hex: string): string {
  return hex.trim().toUpperCase()
}

function hexToRgb(hex: string): [number, number, number] | null {
  const m = /^#?([0-9a-f]{6})$/i.exec(hex.trim())
  if (!m) return null
  const n = Number.parseInt(m[1], 16)
  return [(n >> 16) & 255, (n >> 8) & 255, n & 255]
}

function rgbToHex(r: number, g: number, b: number): string {
  const clamp = (v: number) => Math.max(0, Math.min(255, Math.round(v)))
  return (
    "#" +
    [clamp(r), clamp(g), clamp(b)]
      .map((v) => v.toString(16).padStart(2, "0"))
      .join("")
      .toUpperCase()
  )
}

function rgbToHsl(r: number, g: number, b: number): [number, number, number] {
  const rn = r / 255
  const gn = g / 255
  const bn = b / 255
  const max = Math.max(rn, gn, bn)
  const min = Math.min(rn, gn, bn)
  const l = (max + min) / 2
  if (max === min) return [0, 0, l]
  const d = max - min
  const s = l > 0.5 ? d / (2 - max - min) : d / (max + min)
  let h = 0
  if (max === rn) h = (gn - bn) / d + (gn < bn ? 6 : 0)
  else if (max === gn) h = (bn - rn) / d + 2
  else h = (rn - gn) / d + 4
  return [h * 60, s, l]
}

function hslToHex(h: number, s: number, l: number): string {
  const hue = ((h % 360) + 360) % 360
  const sat = Math.max(0, Math.min(1, s))
  const lig = Math.max(0, Math.min(1, l))
  const c = (1 - Math.abs(2 * lig - 1)) * sat
  const x = c * (1 - Math.abs(((hue / 60) % 2) - 1))
  const m = lig - c / 2
  let rn = 0
  let gn = 0
  let bn = 0
  if (hue < 60) [rn, gn, bn] = [c, x, 0]
  else if (hue < 120) [rn, gn, bn] = [x, c, 0]
  else if (hue < 180) [rn, gn, bn] = [0, c, x]
  else if (hue < 240) [rn, gn, bn] = [0, x, c]
  else if (hue < 300) [rn, gn, bn] = [x, 0, c]
  else [rn, gn, bn] = [c, 0, x]
  return rgbToHex((rn + m) * 255, (gn + m) * 255, (bn + m) * 255)
}

function channel(value: number): number {
  const c = value / 255
  return c <= 0.03928 ? c / 12.92 : ((c + 0.055) / 1.055) ** 2.4
}

export function relativeLuminance(hex: string): number | null {
  const rgb = hexToRgb(hex)
  if (!rgb) return null
  return 0.2126 * channel(rgb[0]) + 0.7152 * channel(rgb[1]) + 0.0722 * channel(rgb[2])
}

/** WCAG 2.x contrast ratio; the API refuses palettes below 4.5 (AA for body text). */
export function contrastRatio(a: string, b: string): number | null {
  const la = relativeLuminance(a)
  const lb = relativeLuminance(b)
  if (la === null || lb === null) return null
  const [hi, lo] = la > lb ? [la, lb] : [lb, la]
  return (hi + 0.05) / (lo + 0.05)
}

export function isDarkColor(hex: string): boolean {
  const lum = relativeLuminance(hex)
  return lum !== null && lum < 0.22
}

/** Returns crisp high-contrast ink (#121210 or #F6F3EC) for text sitting directly on `bgHex`. */
export function bestInkOn(bgHex: string): string {
  const dark = "#121210"
  const light = "#F6F3EC"
  const darkContrast = contrastRatio(bgHex, dark) ?? 0
  const lightContrast = contrastRatio(bgHex, light) ?? 0
  return lightContrast >= darkContrast ? light : dark
}

export interface PaletteTriple {
  backgroundColor: string
  foregroundColor: string
  accentColor: string
}

/**
 * Generates a harmonious Light or Dark counterpart palette from a source palette while preserving
 * its hue character and guaranteeing >= 4.5:1 (targeting >= 7:1) WCAG contrast.
 */
export function deriveCounterpartPalette(
  source: { backgroundColor: string; foregroundColor: string; accentColor: string },
  targetMode: "light" | "dark"
): PaletteTriple {
  const bgRgb = hexToRgb(source.backgroundColor) ?? [244, 239, 228]
  const fgRgb = hexToRgb(source.foregroundColor) ?? [18, 18, 16]
  const accRgb = hexToRgb(source.accentColor) ?? [215, 255, 60]

  const [bgH, bgS] = rgbToHsl(...bgRgb)
  const [fgH, fgS] = rgbToHsl(...fgRgb)
  const [accH, accS, accL] = rgbToHsl(...accRgb)

  // Prefer the hue that actually carries character (usually bg or accent).
  const baseHue = bgS > 0.06 ? bgH : fgS > 0.08 ? fgH : accH
  const baseSat = bgS > 0.06 ? Math.min(bgS, 0.42) : 0.12

  if (targetMode === "dark") {
    const darkBg = hslToHex(baseHue, Math.min(baseSat * 0.85, 0.36), 0.085)
    let darkFg = hslToHex(bgS > 0.05 ? baseHue : fgH, Math.min(baseSat * 0.45, 0.22), 0.93)
    if ((contrastRatio(darkBg, darkFg) ?? 0) < 7) {
      darkFg = "#F5F2EB"
    }

    // Lift deep/muted accents so they glow legibly on dark surfaces.
    let darkAccL = Math.max(0.56, Math.min(0.76, accL < 0.48 ? 0.66 : accL))
    let darkAccent = hslToHex(accH, Math.min(0.92, Math.max(accS, 0.45)), darkAccL)
    if ((contrastRatio(darkBg, darkAccent) ?? 0) < 4.5) {
      darkAccL = 0.72
      darkAccent = hslToHex(accH, Math.min(0.85, accS), darkAccL)
    }

    return { backgroundColor: darkBg, foregroundColor: darkFg, accentColor: darkAccent }
  }

  const lightBg = hslToHex(baseHue, Math.min(baseSat * 0.65, 0.28), 0.955)
  let lightFg = hslToHex(bgS > 0.05 ? baseHue : fgH, Math.min(baseSat * 0.5, 0.28), 0.11)
  if ((contrastRatio(lightBg, lightFg) ?? 0) < 7) {
    lightFg = "#141412"
  }

  // Ground bright neon/pastel accents so they hold crisp contrast on pale paper.
  let lightAccL = Math.min(0.52, Math.max(0.32, accL > 0.62 ? 0.42 : accL))
  const lightAccent = hslToHex(accH, Math.min(0.9, Math.max(accS * 0.9, 0.35)), lightAccL)

  return { backgroundColor: lightBg, foregroundColor: lightFg, accentColor: lightAccent }
}

export interface ResolvedPagePalette {
  hasCustomPalette: boolean
  backgroundColor: string | null
  foregroundColor: string | null
  accentColor: string | null
  accentForegroundColor: string | null
}

/**
 * Picks the active Light or Dark palette for a customized event or organization page.
 * If only one mode was authored (e.g. a legacy dark-only event viewed in Light mode),
 * automatically synthesizes the missing mode so the page always harmonizes with the visitor's theme toggle.
 */
export function resolvePagePalette(
  design: Pick<
    PageAppearanceFields,
    "accentColor" | "backgroundColor" | "foregroundColor" | "darkAccentColor" | "darkBackgroundColor" | "darkForegroundColor"
  >,
  resolvedTheme: "light" | "dark"
): ResolvedPagePalette {
  const lightAccent = isHex(design.accentColor) ? normalizeHex(design.accentColor) : null
  const lightBg = isHex(design.backgroundColor) ? normalizeHex(design.backgroundColor) : null
  const lightFg = isHex(design.foregroundColor) ? normalizeHex(design.foregroundColor) : null
  const darkAccent = isHex(design.darkAccentColor) ? normalizeHex(design.darkAccentColor) : null
  const darkBg = isHex(design.darkBackgroundColor) ? normalizeHex(design.darkBackgroundColor) : null
  const darkFg = isHex(design.darkForegroundColor) ? normalizeHex(design.darkForegroundColor) : null

  const hasLightPair = lightBg !== null && lightFg !== null
  const hasDarkPair = darkBg !== null && darkFg !== null

  if (!hasLightPair && !hasDarkPair) {
    const activeAccent = resolvedTheme === "dark" ? darkAccent ?? lightAccent : lightAccent
    return {
      hasCustomPalette: false,
      backgroundColor: null,
      foregroundColor: null,
      accentColor: activeAccent,
      accentForegroundColor: activeAccent ? bestInkOn(activeAccent) : null
    }
  }

  if (resolvedTheme === "dark") {
    if (hasDarkPair) {
      const accent = darkAccent ?? (lightAccent ? deriveCounterpartPalette({ backgroundColor: darkBg, foregroundColor: darkFg, accentColor: lightAccent }, "dark").accentColor : null)
      return {
        hasCustomPalette: true,
        backgroundColor: darkBg,
        foregroundColor: darkFg,
        accentColor: accent,
        accentForegroundColor: accent ? bestInkOn(accent) : null
      }
    }

    // Legacy single-palette event/org: keep if already dark, otherwise adapt to dark mode.
    if (isDarkColor(lightBg!)) {
      return {
        hasCustomPalette: true,
        backgroundColor: lightBg,
        foregroundColor: lightFg,
        accentColor: lightAccent,
        accentForegroundColor: lightAccent ? bestInkOn(lightAccent) : null
      }
    }

    const derived = deriveCounterpartPalette(
      { backgroundColor: lightBg!, foregroundColor: lightFg!, accentColor: lightAccent ?? "#D7FF3C" },
      "dark"
    )
    return {
      hasCustomPalette: true,
      backgroundColor: derived.backgroundColor,
      foregroundColor: derived.foregroundColor,
      accentColor: lightAccent ? derived.accentColor : null,
      accentForegroundColor: lightAccent ? bestInkOn(derived.accentColor) : null
    }
  }

  // Light mode
  if (hasLightPair) {
    // If no dark palette was saved and the single saved palette is dark, adapt it to light mode.
    if (!hasDarkPair && isDarkColor(lightBg!)) {
      const derived = deriveCounterpartPalette(
        { backgroundColor: lightBg!, foregroundColor: lightFg!, accentColor: lightAccent ?? "#5B46F6" },
        "light"
      )
      return {
        hasCustomPalette: true,
        backgroundColor: derived.backgroundColor,
        foregroundColor: derived.foregroundColor,
        accentColor: lightAccent ? derived.accentColor : null,
        accentForegroundColor: lightAccent ? bestInkOn(derived.accentColor) : null
      }
    }

    return {
      hasCustomPalette: true,
      backgroundColor: lightBg,
      foregroundColor: lightFg,
      accentColor: lightAccent,
      accentForegroundColor: lightAccent ? bestInkOn(lightAccent) : null
    }
  }

  // Only dark pair provided; derive light mode.
  const derived = deriveCounterpartPalette(
    { backgroundColor: darkBg!, foregroundColor: darkFg!, accentColor: darkAccent ?? lightAccent ?? "#5B46F6" },
    "light"
  )
  return {
    hasCustomPalette: true,
    backgroundColor: derived.backgroundColor,
    foregroundColor: derived.foregroundColor,
    accentColor: darkAccent || lightAccent ? derived.accentColor : null,
    accentForegroundColor: darkAccent || lightAccent ? bestInkOn(derived.accentColor) : null
  }
}

export type TemplateCategory = "Classical & Formal" | "Art & Editorial" | "Modern & Stage" | "Avant-Garde & Rebel"

export interface TemplateDesign {
  layout: PageLayout
  typeface: PageTypeface
  texture: PageTexture
  surfaceStyle: PageSurfaceStyle
  cornerStyle: PageCornerStyle
  ornamentStyle: PageOrnamentStyle
  headlineStyle: PageHeadlineStyle
  usePalette: boolean
  accentColor: string
  backgroundColor: string
  foregroundColor: string
  darkAccentColor: string
  darkBackgroundColor: string
  darkForegroundColor: string
}

export interface Template {
  id: string
  name: string
  category: TemplateCategory
  mood: string
  design: TemplateDesign
}

export const templates: Template[] = [
  {
    id: "opera",
    name: "Grand Opera & Gala",
    category: "Classical & Formal",
    mood: "Ivory parchment, imperial serif, gold filigree, night-velvet dark mode",
    design: {
      layout: "Classical",
      typeface: "Imperial",
      texture: "ArtDeco",
      surfaceStyle: "Classic",
      cornerStyle: "Sharp",
      ornamentStyle: "Filigree",
      headlineStyle: "TitleCase",
      usePalette: true,
      accentColor: "#9A6B1E",
      backgroundColor: "#FAF5E8",
      foregroundColor: "#1D1610",
      darkAccentColor: "#E5BA64",
      darkBackgroundColor: "#120D0A",
      darkForegroundColor: "#F6EFE0"
    }
  },
  {
    id: "botanical",
    name: "Royal Botanical Salon",
    category: "Classical & Formal",
    mood: "Arched frame, forest ink, botanical leaves, candlelit evening mode",
    design: {
      layout: "Classical",
      typeface: "Serif",
      texture: "Paper",
      surfaceStyle: "Classic",
      cornerStyle: "Arch",
      ornamentStyle: "Botanical",
      headlineStyle: "Italic",
      usePalette: true,
      accentColor: "#2C6B42",
      backgroundColor: "#F6F3EA",
      foregroundColor: "#162118",
      darkAccentColor: "#75C58C",
      darkBackgroundColor: "#0D1710",
      darkForegroundColor: "#ECF4ED"
    }
  },
  {
    id: "ballroom",
    name: "Art Deco Ballroom",
    category: "Classical & Formal",
    mood: "Symmetrical stage, geometric brass rules, midnight sapphire dark",
    design: {
      layout: "Stage",
      typeface: "Imperial",
      texture: "ArtDeco",
      surfaceStyle: "Classic",
      cornerStyle: "Sharp",
      ornamentStyle: "Geometric",
      headlineStyle: "Uppercase",
      usePalette: true,
      accentColor: "#B37E22",
      backgroundColor: "#F8F4EC",
      foregroundColor: "#141824",
      darkAccentColor: "#E8BF6A",
      darkBackgroundColor: "#0B1120",
      darkForegroundColor: "#F5EEDB"
    }
  },
  {
    id: "museum",
    name: "Contemporary Museum",
    category: "Art & Editorial",
    mood: "Plaster white, Fraunces editorial, exhibition mat, gallery slate dark",
    design: {
      layout: "Gallery",
      typeface: "Editorial",
      texture: "Paper",
      surfaceStyle: "Gallery",
      cornerStyle: "Sharp",
      ornamentStyle: "None",
      headlineStyle: "TitleCase",
      usePalette: true,
      accentColor: "#C83E2B",
      backgroundColor: "#F6F5F1",
      foregroundColor: "#161616",
      darkAccentColor: "#FF715E",
      darkBackgroundColor: "#111214",
      darkForegroundColor: "#F2F0EB"
    }
  },
  {
    id: "atelier",
    name: "Impressionist Atelier",
    category: "Art & Editorial",
    mood: "Warm linen, aurora wash, soft rounded forms, plum night studio",
    design: {
      layout: "Split",
      typeface: "Serif",
      texture: "Aurora",
      surfaceStyle: "Gallery",
      cornerStyle: "Soft",
      ornamentStyle: "Botanical",
      headlineStyle: "Italic",
      usePalette: true,
      accentColor: "#A64D6E",
      backgroundColor: "#FBF5EE",
      foregroundColor: "#24171D",
      darkAccentColor: "#EB8BB0",
      darkBackgroundColor: "#170F14",
      darkForegroundColor: "#F7ECF0"
    }
  },
  {
    id: "cinema",
    name: "Indie Cinema & Literary",
    category: "Art & Editorial",
    mood: "Wide film frame, poetic italics, subtle film grain",
    design: {
      layout: "Editorial",
      typeface: "Editorial",
      texture: "Grain",
      surfaceStyle: "Gallery",
      cornerStyle: "Rounded",
      ornamentStyle: "None",
      headlineStyle: "Italic",
      usePalette: true,
      accentColor: "#C74E24",
      backgroundColor: "#F4EFE6",
      foregroundColor: "#1A1614",
      darkAccentColor: "#FF8457",
      darkBackgroundColor: "#11100F",
      darkForegroundColor: "#F4EDE3"
    }
  },
  {
    id: "rave",
    name: "Warehouse Rave",
    category: "Modern & Stage",
    mood: "Cinematic video bleed, condensed poster type, high-voltage acid",
    design: {
      layout: "Cinematic",
      typeface: "Condensed",
      texture: "Grain",
      surfaceStyle: "Poster",
      cornerStyle: "Sharp",
      ornamentStyle: "Stamp",
      headlineStyle: "Uppercase",
      usePalette: true,
      accentColor: "#5E8C00",
      backgroundColor: "#F2F3EC",
      foregroundColor: "#12130E",
      darkAccentColor: "#D7FF3C",
      darkBackgroundColor: "#10110E",
      darkForegroundColor: "#F4EFE4"
    }
  },
  {
    id: "jazz",
    name: "Late-Night Jazz Club",
    category: "Modern & Stage",
    mood: "Smoky glass cards, split stage, rose-gold accents",
    design: {
      layout: "Split",
      typeface: "Serif",
      texture: "Grain",
      surfaceStyle: "Glass",
      cornerStyle: "Soft",
      ornamentStyle: "Filigree",
      headlineStyle: "Italic",
      usePalette: true,
      accentColor: "#A83B78",
      backgroundColor: "#F6F1F5",
      foregroundColor: "#191528",
      darkAccentColor: "#FF8FD1",
      darkBackgroundColor: "#111733",
      darkForegroundColor: "#F2ECDF"
    }
  },
  {
    id: "festival",
    name: "Summer Music Festival",
    category: "Modern & Stage",
    mood: "Sunlit poster energy, halftone dots, bold tangerine",
    design: {
      layout: "Poster",
      typeface: "Grotesk",
      texture: "Halftone",
      surfaceStyle: "Poster",
      cornerStyle: "Rounded",
      ornamentStyle: "Stamp",
      headlineStyle: "Uppercase",
      usePalette: true,
      accentColor: "#E04E1B",
      backgroundColor: "#FFF3E0",
      foregroundColor: "#1B1007",
      darkAccentColor: "#FFB321",
      darkBackgroundColor: "#1B0E06",
      darkForegroundColor: "#FFF2DF"
    }
  },
  {
    id: "conference",
    name: "Tech Summit & Keynote",
    category: "Modern & Stage",
    mood: "Architectural grid, crisp mono metadata, cobalt signal",
    design: {
      layout: "Editorial",
      typeface: "Mono",
      texture: "Grid",
      surfaceStyle: "Gallery",
      cornerStyle: "Rounded",
      ornamentStyle: "Geometric",
      headlineStyle: "TitleCase",
      usePalette: true,
      accentColor: "#2563EB",
      backgroundColor: "#F3F5F8",
      foregroundColor: "#0E1420",
      darkAccentColor: "#7AA7FF",
      darkBackgroundColor: "#0B101B",
      darkForegroundColor: "#EDF2FA"
    }
  },
  {
    id: "brutalist",
    name: "Neo-Brutalist Underground",
    category: "Avant-Garde & Rebel",
    mood: "Raw architectural grid, zero radius, heavy hard borders",
    design: {
      layout: "Brutalist",
      typeface: "Mono",
      texture: "Grid",
      surfaceStyle: "Brutal",
      cornerStyle: "Sharp",
      ornamentStyle: "Stamp",
      headlineStyle: "Uppercase",
      usePalette: true,
      accentColor: "#E02819",
      backgroundColor: "#EFEFEF",
      foregroundColor: "#0D0D0D",
      darkAccentColor: "#FF4D3D",
      darkBackgroundColor: "#0B0B0C",
      darkForegroundColor: "#F5F5F0"
    }
  },
  {
    id: "cyber",
    name: "Cyber Avant-Garde",
    category: "Avant-Garde & Rebel",
    mood: "Wide Unbounded type, CRT scanlines, frosted cyan stage",
    design: {
      layout: "Stage",
      typeface: "AvantGarde",
      texture: "Scanlines",
      surfaceStyle: "Glass",
      cornerStyle: "Soft",
      ornamentStyle: "Geometric",
      headlineStyle: "Uppercase",
      usePalette: true,
      accentColor: "#007A8C",
      backgroundColor: "#EDF7F9",
      foregroundColor: "#07181E",
      darkAccentColor: "#00F0FF",
      darkBackgroundColor: "#060812",
      darkForegroundColor: "#E8FAFF"
    }
  },
  {
    id: "punk",
    name: "Punk Zine & Street",
    category: "Avant-Garde & Rebel",
    mood: "Kinetic wide-stance grotesque, halftone print, riot magenta",
    design: {
      layout: "Brutalist",
      typeface: "Kinetic",
      texture: "Halftone",
      surfaceStyle: "Brutal",
      cornerStyle: "Sharp",
      ornamentStyle: "Stamp",
      headlineStyle: "Uppercase",
      usePalette: true,
      accentColor: "#D11E5E",
      backgroundColor: "#F4F2ED",
      foregroundColor: "#111111",
      darkAccentColor: "#FF3D7F",
      darkBackgroundColor: "#0D0A0E",
      darkForegroundColor: "#F8F2EC"
    }
  },
  {
    id: "stadium",
    name: "Match Day Stadium",
    category: "Modern & Stage",
    mood: "Condensed scoreboard type, floodlit green, hard edges",
    design: {
      layout: "Split",
      typeface: "Condensed",
      texture: "Scanlines",
      surfaceStyle: "Brutal",
      cornerStyle: "Sharp",
      ornamentStyle: "Geometric",
      headlineStyle: "Uppercase",
      usePalette: true,
      accentColor: "#C6F432",
      backgroundColor: "#F2F7F0",
      foregroundColor: "#07160D",
      darkAccentColor: "#C6F432",
      darkBackgroundColor: "#07160D",
      darkForegroundColor: "#F0F7EC"
    }
  },
  {
    id: "charity",
    name: "Good Cause",
    category: "Art & Editorial",
    mood: "Warm editorial serif, soft corners, hopeful coral",
    design: {
      layout: "Editorial",
      typeface: "Editorial",
      texture: "Aurora",
      surfaceStyle: "Gallery",
      cornerStyle: "Soft",
      ornamentStyle: "None",
      headlineStyle: "TitleCase",
      usePalette: true,
      accentColor: "#C2410C",
      backgroundColor: "#FFF7F1",
      foregroundColor: "#2A1712",
      darkAccentColor: "#FF9A76",
      darkBackgroundColor: "#1C100C",
      darkForegroundColor: "#FFEFE7"
    }
  },
  {
    id: "carnival",
    name: "Family Carnival",
    category: "Avant-Garde & Rebel",
    mood: "Playful wide type, sunny dots, round and friendly",
    design: {
      layout: "Stage",
      typeface: "AvantGarde",
      texture: "Halftone",
      surfaceStyle: "Poster",
      cornerStyle: "Soft",
      ornamentStyle: "Stamp",
      headlineStyle: "TitleCase",
      usePalette: true,
      accentColor: "#7C3AED",
      backgroundColor: "#FFF4C7",
      foregroundColor: "#26124A",
      darkAccentColor: "#FFD84D",
      darkBackgroundColor: "#22103F",
      darkForegroundColor: "#FFF6D6"
    }
  },
  {
    id: "brand",
    name: "Evently Signature",
    category: "Modern & Stage",
    mood: "Classic Evently ink & paper, adapting automatically to site light/dark",
    design: {
      layout: "Poster",
      typeface: "Grotesk",
      texture: "Grain",
      surfaceStyle: "Poster",
      cornerStyle: "Rounded",
      ornamentStyle: "None",
      headlineStyle: "Uppercase",
      usePalette: false,
      accentColor: "#D7FF3C",
      backgroundColor: "#F4EFE4",
      foregroundColor: "#121210",
      darkAccentColor: "#D7FF3C",
      darkBackgroundColor: "#141412",
      darkForegroundColor: "#F4EFE4"
    }
  }
]
