import { useState } from "react"
import { Check, Copy, Monitor, Moon, Sparkles, Smartphone, Sun, TriangleAlert, Wand2 } from "lucide-react"

import type {
  EventDetail,
  OrganizationEventListStyle,
  PageCornerStyle,
  PageHeadlineStyle,
  PageLayout,
  PageOrnamentStyle,
  PageSurfaceStyle,
  PageTexture,
  PageTypeface
} from "@/shared/events"
import {
  eventDisplayClass,
  OrnamentCorners,
  OrnamentDivider,
  pageHeadlineClass,
  pageSurfaceClasses,
  pageThemeStyle,
  TextureOverlay
} from "@/shared/events"
import { MediaFrame } from "@/shared/events"
import {
  contrastRatio,
  deriveCounterpartPalette,
  isHex,
  templates,
  type OrganizationDesignState,
  type TemplateCategory
} from "./design"
import { useCurrentOrg } from "./org-context"
import { Button } from "@/shared/ui/button"
import { Input } from "@/shared/ui/input"
import { Label } from "@/shared/ui/label"
import { useI18n, type TranslationKey } from "@/shared/i18n"
import { safeHttpUrl } from "@/shared/lib/safe-url"
import { cn } from "@/shared/lib/utils"

const categories: { value: "All" | TemplateCategory; labelKey: TranslationKey }[] = [
  { value: "All", labelKey: "studio.designer.categories.all" },
  { value: "Classical & Formal", labelKey: "studio.designer.categories.classical" },
  { value: "Art & Editorial", labelKey: "studio.designer.categories.art" },
  { value: "Modern & Stage", labelKey: "studio.designer.categories.modern" },
  { value: "Avant-Garde & Rebel", labelKey: "studio.designer.categories.rebel" }
]

const layouts: { value: PageLayout; labelKey: TranslationKey; hintKey: TranslationKey }[] = [
  { value: "Poster", labelKey: "studio.designer.layouts.Poster.label", hintKey: "studio.designer.layouts.Poster.hint" },
  { value: "Cinematic", labelKey: "studio.designer.layouts.Cinematic.label", hintKey: "studio.designer.layouts.Cinematic.hint" },
  { value: "Editorial", labelKey: "studio.designer.layouts.Editorial.label", hintKey: "studio.designer.layouts.Editorial.hint" },
  { value: "Split", labelKey: "studio.designer.layouts.Split.label", hintKey: "studio.designer.layouts.Split.hint" },
  { value: "Classical", labelKey: "studio.designer.layouts.Classical.label", hintKey: "studio.designer.layouts.Classical.hint" },
  { value: "Gallery", labelKey: "studio.designer.layouts.Gallery.label", hintKey: "studio.designer.layouts.Gallery.hint" },
  { value: "Brutalist", labelKey: "studio.designer.layouts.Brutalist.label", hintKey: "studio.designer.layouts.Brutalist.hint" },
  { value: "Stage", labelKey: "studio.designer.layouts.Stage.label", hintKey: "studio.designer.layouts.Stage.hint" }
]

const typefaces: { value: PageTypeface; labelKey: TranslationKey; sampleFamily: string }[] = [
  { value: "Grotesk", labelKey: "studio.designer.typefaces.Grotesk", sampleFamily: `"Bricolage Grotesque Variable", sans-serif` },
  { value: "Condensed", labelKey: "studio.designer.typefaces.Condensed", sampleFamily: `"Oswald Variable", sans-serif` },
  { value: "Serif", labelKey: "studio.designer.typefaces.Serif", sampleFamily: `"Playfair Display Variable", serif` },
  { value: "Mono", labelKey: "studio.designer.typefaces.Mono", sampleFamily: `"JetBrains Mono Variable", monospace` },
  { value: "Imperial", labelKey: "studio.designer.typefaces.Imperial", sampleFamily: `"Cormorant Garamond Variable", serif` },
  { value: "Editorial", labelKey: "studio.designer.typefaces.Editorial", sampleFamily: `"Fraunces Variable", serif` },
  { value: "AvantGarde", labelKey: "studio.designer.typefaces.AvantGarde", sampleFamily: `"Unbounded Variable", sans-serif` },
  { value: "Kinetic", labelKey: "studio.designer.typefaces.Kinetic", sampleFamily: `"Space Grotesk Variable", sans-serif` }
]

const headlineStyles: { value: PageHeadlineStyle; labelKey: TranslationKey }[] = [
  { value: "Uppercase", labelKey: "studio.designer.headlines.Uppercase" },
  { value: "TitleCase", labelKey: "studio.designer.headlines.TitleCase" },
  { value: "Italic", labelKey: "studio.designer.headlines.Italic" }
]

const surfaceStyles: { value: PageSurfaceStyle; labelKey: TranslationKey }[] = [
  { value: "Poster", labelKey: "studio.designer.surfaces.Poster" },
  { value: "Classic", labelKey: "studio.designer.surfaces.Classic" },
  { value: "Gallery", labelKey: "studio.designer.surfaces.Gallery" },
  { value: "Glass", labelKey: "studio.designer.surfaces.Glass" },
  { value: "Brutal", labelKey: "studio.designer.surfaces.Brutal" }
]

const cornerStyles: { value: PageCornerStyle; labelKey: TranslationKey }[] = [
  { value: "Rounded", labelKey: "studio.designer.corners.Rounded" },
  { value: "Sharp", labelKey: "studio.designer.corners.Sharp" },
  { value: "Soft", labelKey: "studio.designer.corners.Soft" },
  { value: "Arch", labelKey: "studio.designer.corners.Arch" }
]

const textures: PageTexture[] = ["Grain", "Paper", "ArtDeco", "Aurora", "Halftone", "Grid", "Scanlines", "None"]

const ornaments: PageOrnamentStyle[] = ["None", "Filigree", "Botanical", "Geometric", "Stamp"]

const eventListStyles: { value: OrganizationEventListStyle; labelKey: TranslationKey; hintKey: TranslationKey }[] = [
  { value: "Grid", labelKey: "studio.designer.eventListStyles.Grid.label", hintKey: "studio.designer.eventListStyles.Grid.hint" },
  { value: "Lineup", labelKey: "studio.designer.eventListStyles.Lineup.label", hintKey: "studio.designer.eventListStyles.Lineup.hint" },
  { value: "Editorial", labelKey: "studio.designer.eventListStyles.Editorial.label", hintKey: "studio.designer.eventListStyles.Editorial.hint" }
]

function LayoutDiagram({ layout }: { layout: PageLayout }) {
  switch (layout) {
    case "Cinematic":
      return (
        <svg viewBox="0 0 44 28" className="h-7 w-11 shrink-0" aria-hidden>
          <rect x="1" y="1" width="42" height="26" rx="2" fill="currentColor" fillOpacity="0.16" stroke="currentColor" strokeWidth="1.5" />
          <rect x="5" y="17" width="22" height="3" rx="1" fill="currentColor" />
          <rect x="5" y="22" width="14" height="2" rx="1" fill="currentColor" fillOpacity="0.55" />
        </svg>
      )
    case "Editorial":
      return (
        <svg viewBox="0 0 44 28" className="h-7 w-11 shrink-0" aria-hidden>
          <rect x="3" y="3" width="28" height="4" rx="1" fill="currentColor" />
          <rect x="3" y="9" width="18" height="2" rx="1" fill="currentColor" fillOpacity="0.5" />
          <rect x="3" y="13" width="38" height="12" rx="2" fill="currentColor" fillOpacity="0.2" stroke="currentColor" strokeWidth="1.5" />
        </svg>
      )
    case "Split":
      return (
        <svg viewBox="0 0 44 28" className="h-7 w-11 shrink-0" aria-hidden>
          <rect x="1" y="1" width="42" height="26" rx="2" fill="none" stroke="currentColor" strokeWidth="1.5" />
          <line x1="22" y1="1" x2="22" y2="27" stroke="currentColor" strokeWidth="1.5" />
          <rect x="23" y="2" width="19" height="24" fill="currentColor" fillOpacity="0.18" />
          <rect x="4" y="16" width="14" height="3" rx="1" fill="currentColor" />
          <rect x="4" y="21" width="10" height="2" rx="1" fill="currentColor" fillOpacity="0.55" />
        </svg>
      )
    case "Classical":
      return (
        <svg viewBox="0 0 44 28" className="h-7 w-11 shrink-0" aria-hidden>
          <rect x="2" y="2" width="40" height="24" rx="2" fill="none" stroke="currentColor" strokeWidth="1.5" />
          <rect x="12" y="5" width="20" height="3" rx="1" fill="currentColor" />
          <path d="M15 24 V16 A7 7 0 0 1 29 16 V24 Z" fill="currentColor" fillOpacity="0.22" stroke="currentColor" strokeWidth="1.2" />
        </svg>
      )
    case "Gallery":
      return (
        <svg viewBox="0 0 44 28" className="h-7 w-11 shrink-0" aria-hidden>
          <rect x="3" y="9" width="16" height="3" rx="1" fill="currentColor" />
          <rect x="3" y="14" width="12" height="2" rx="1" fill="currentColor" fillOpacity="0.5" />
          <rect x="23" y="3" width="18" height="22" fill="none" stroke="currentColor" strokeWidth="1.5" />
          <rect x="26" y="6" width="12" height="16" fill="currentColor" fillOpacity="0.22" />
        </svg>
      )
    case "Brutalist":
      return (
        <svg viewBox="0 0 44 28" className="h-7 w-11 shrink-0" aria-hidden>
          <rect x="1" y="1" width="40" height="24" fill="none" stroke="currentColor" strokeWidth="2" />
          <line x1="1" y1="8" x2="41" y2="8" stroke="currentColor" strokeWidth="1.5" />
          <line x1="25" y1="8" x2="25" y2="25" stroke="currentColor" strokeWidth="1.5" />
          <rect x="4" y="12" width="17" height="4" fill="currentColor" />
          <rect x="27" y="10" width="12" height="13" fill="currentColor" fillOpacity="0.25" />
        </svg>
      )
    case "Stage":
      return (
        <svg viewBox="0 0 44 28" className="h-7 w-11 shrink-0" aria-hidden>
          <rect x="11" y="3" width="22" height="3" rx="1" fill="currentColor" />
          <rect x="15" y="8" width="14" height="2" rx="1" fill="currentColor" fillOpacity="0.5" />
          <rect x="6" y="12" width="32" height="13" rx="2" fill="currentColor" fillOpacity="0.2" stroke="currentColor" strokeWidth="1.5" />
        </svg>
      )
    default:
      return (
        <svg viewBox="0 0 44 28" className="h-7 w-11 shrink-0" aria-hidden>
          <rect x="2" y="3" width="16" height="22" rx="2" fill="currentColor" fillOpacity="0.22" stroke="currentColor" strokeWidth="1.5" />
          <rect x="22" y="14" width="18" height="3.5" rx="1" fill="currentColor" />
          <rect x="22" y="20" width="13" height="2" rx="1" fill="currentColor" fillOpacity="0.55" />
        </svg>
      )
  }
}

function Choice<T extends string>({
  value,
  current,
  onPick,
  className,
  children
}: {
  value: T
  current: T
  onPick: (v: T) => void
  className?: string
  children: React.ReactNode
}) {
  return (
    <button
      type="button"
      aria-pressed={current === value}
      onClick={() => onPick(value)}
      className={cn(
        "rounded-md border-2 px-3 py-2 text-left text-sm transition-colors",
        current === value ? "border-border-strong bg-foreground text-background" : "border-border hover:border-border-strong",
        className
      )}
    >
      {children}
    </button>
  )
}

function ColorField({ id, label, value, onChange }: { id: string; label: string; value: string; onChange: (v: string) => void }) {
  const { t } = useI18n()
  return (
    <div className="space-y-1.5">
      <Label htmlFor={id}>{label}</Label>
      <div className="flex items-center gap-2">
        <input
          id={`${id}-picker`}
          type="color"
          aria-label={t("studio.designer.pick", { name: label })}
          value={isHex(value) ? value : "#000000"}
          onChange={(e) => onChange(e.target.value.toUpperCase())}
          className="h-10 w-12 shrink-0 cursor-pointer rounded-md border-2 border-input bg-transparent"
        />
        <Input id={id} value={value} onChange={(e) => onChange(e.target.value)} className="font-mono uppercase" maxLength={7} />
      </div>
    </div>
  )
}

function ContrastReadout({ ratio, mode }: { ratio: number | null; mode: "Light" | "Dark" }) {
  const { t } = useI18n()
  const ok = ratio !== null && ratio >= 4.5
  return (
    <p className={cn("flex items-center gap-1.5 text-xs font-semibold sm:col-span-3", ok ? "text-success" : "text-destructive")}>
      {ok ? <Check className="size-3.5 shrink-0" /> : <TriangleAlert className="size-3.5 shrink-0" />}
      {t("studio.designer.contrastLine", {
        mode: mode === "Light" ? t("studio.designer.modeLight") : t("studio.designer.modeDark"),
        ratio: ratio ? ratio.toFixed(1) : "?",
        status: ok ? t("studio.designer.contrastOk") : t("studio.designer.contrastLow")
      })}
    </p>
  )
}

function LivePreview({
  mode,
  title,
  design,
  event
}: {
  mode: "event" | "organization"
  title: string
  design: OrganizationDesignState
  event?: EventDetail
}) {
  const { t } = useI18n()
  const [previewTheme, setPreviewTheme] = useState<"light" | "dark">("light")
  const [viewport, setViewport] = useState<"desktop" | "mobile">("desktop")

  const themeInput = {
    typeface: design.typeface,
    cornerStyle: design.cornerStyle,
    accentColor: design.accentColor,
    backgroundColor: design.usePalette ? design.backgroundColor : null,
    foregroundColor: design.usePalette ? design.foregroundColor : null,
    darkAccentColor: design.usePalette && design.useDarkPalette ? design.darkAccentColor : null,
    darkBackgroundColor: design.usePalette && design.useDarkPalette ? design.darkBackgroundColor : null,
    darkForegroundColor: design.usePalette && design.useDarkPalette ? design.darkForegroundColor : null
  }

  const safeBanner = safeHttpUrl(design.heroBannerUrl)
  const safeEventImg = event ? safeHttpUrl(event.images.find((m) => m.kind === "Image")?.imageUrl) : null
  const media = safeBanner ?? safeEventImg
  const lead = event?.images.find((m) => m.kind === "Video")
  const surfaces = pageSurfaceClasses(design.surfaceStyle, design.cornerStyle)
  const headlineCase = pageHeadlineClass(design.headlineStyle)

  const visual =
    design.layout === "Cinematic" && lead ? (
      <MediaFrame media={lead} autoPlay className="h-full w-full" />
    ) : media ? (
      <img src={media} alt="" className="h-full w-full object-cover" />
    ) : (
      <div
        className="h-full w-full"
        style={{
          background:
            "radial-gradient(circle at 25% 25%, var(--page-accent, var(--volt)), color-mix(in oklch, var(--background) 70%, var(--foreground)))"
        }}
      />
    )

  return (
    <div className="space-y-3">
      <div className="flex flex-wrap items-center justify-between gap-2">
        <p className="label-micro">{t("studio.designer.livePreview")}</p>
        <div className="flex items-center gap-1.5">
          <div className="inline-flex rounded-md border-2 border-border bg-background p-0.5" role="group" aria-label={t("studio.designer.previewMode")}>
            <button
              type="button"
              onClick={() => setPreviewTheme("light")}
              aria-pressed={previewTheme === "light"}
              className={cn(
                "flex items-center gap-1 rounded px-2 py-1 text-xs font-semibold",
                previewTheme === "light" ? "bg-foreground text-background" : "text-muted-foreground"
              )}
            >
              <Sun className="size-3.5" /> {t("studio.designer.modeLight")}
            </button>
            <button
              type="button"
              onClick={() => setPreviewTheme("dark")}
              aria-pressed={previewTheme === "dark"}
              className={cn(
                "flex items-center gap-1 rounded px-2 py-1 text-xs font-semibold",
                previewTheme === "dark" ? "bg-foreground text-background" : "text-muted-foreground"
              )}
            >
              <Moon className="size-3.5" /> {t("studio.designer.modeDark")}
            </button>
          </div>
          <div className="inline-flex rounded-md border-2 border-border bg-background p-0.5" role="group" aria-label={t("studio.designer.previewWidth")}>
            <button
              type="button"
              onClick={() => setViewport("desktop")}
              aria-pressed={viewport === "desktop"}
              aria-label={t("studio.designer.desktopPreview")}
              className={cn("rounded p-1.5", viewport === "desktop" ? "bg-foreground text-background" : "text-muted-foreground")}
            >
              <Monitor className="size-3.5" />
            </button>
            <button
              type="button"
              onClick={() => setViewport("mobile")}
              aria-pressed={viewport === "mobile"}
              aria-label={t("studio.designer.mobilePreview")}
              className={cn("rounded p-1.5", viewport === "mobile" ? "bg-foreground text-background" : "text-muted-foreground")}
            >
              <Smartphone className="size-3.5" />
            </button>
          </div>
        </div>
      </div>

      <div
        style={pageThemeStyle(themeInput, previewTheme)}
        className={cn(
          "relative isolate mx-auto overflow-hidden rounded-lg border-2 border-border-strong bg-background text-foreground transition-all duration-300",
          viewport === "mobile" ? "max-w-[23rem]" : "w-full"
        )}
      >
        <TextureOverlay texture={design.texture} className="-z-10" />
        <div className="pointer-events-none select-none" aria-hidden>
          {design.layout === "Cinematic" ? (
            <div className="relative h-72 bg-ink text-paper">
              <div className="absolute inset-0">{visual}</div>
              <div className="absolute inset-0 bg-gradient-to-t from-black/85 via-black/30 to-transparent" />
              <OrnamentCorners ornament={design.ornamentStyle} />
              <div className="absolute inset-x-0 bottom-0 p-5">
                <p className={cn(eventDisplayClass, headlineCase, "text-3xl sm:text-4xl")}>{title}</p>
                {design.tagline && <p className="mt-2 text-xs opacity-85">{design.tagline}</p>}
              </div>
            </div>
          ) : design.layout === "Classical" ? (
            <div className="p-4">
              <div className={cn("relative overflow-hidden p-5 text-center", surfaces.card)}>
                <OrnamentCorners ornament={design.ornamentStyle} />
                <p className={cn(eventDisplayClass, headlineCase, "text-3xl")}>{title}</p>
                {design.tagline && <p className="mt-1.5 text-xs text-muted-foreground">{design.tagline}</p>}
                <OrnamentDivider ornament={design.ornamentStyle} className="my-4" />
                <div className={cn("mx-auto aspect-[16/9] max-w-xs overflow-hidden", surfaces.heroFrame)}>{visual}</div>
              </div>
            </div>
          ) : design.layout === "Gallery" ? (
            <div className={cn("grid gap-4 p-5", viewport === "desktop" ? "grid-cols-2 items-center" : "grid-cols-1")}>
              <div className="space-y-2">
                <p className={cn(eventDisplayClass, headlineCase, "text-3xl")}>{title}</p>
                {design.tagline && <p className="text-xs text-muted-foreground">{design.tagline}</p>}
                <OrnamentDivider ornament={design.ornamentStyle} className="my-3" />
              </div>
              <div className={cn("relative aspect-[4/3] overflow-hidden", surfaces.heroFrame)}>
                {visual}
                <OrnamentCorners ornament={design.ornamentStyle} />
              </div>
            </div>
          ) : design.layout === "Brutalist" ? (
            <div className="p-4">
              <div className="relative border-[3px] border-border-strong bg-card shadow-[5px_5px_0_0_var(--border-strong)]">
                <OrnamentCorners ornament={design.ornamentStyle} />
                <div className="border-b-[3px] border-border-strong px-3 py-1.5 font-mono text-[10px] font-bold uppercase">
                  {mode === "organization" ? `/${design.location || "organizer"}` : "LIVE EDITION"}
                </div>
                <div className={cn("grid gap-3 p-4", viewport === "desktop" ? "grid-cols-[1.2fr_1fr]" : "grid-cols-1")}>
                  <div>
                    <p className={cn(eventDisplayClass, headlineCase, "text-3xl")}>{title}</p>
                    {design.tagline && <p className="mt-1.5 text-xs text-muted-foreground">{design.tagline}</p>}
                  </div>
                  <div className="aspect-[4/3] overflow-hidden border-[3px] border-border-strong">{visual}</div>
                </div>
              </div>
            </div>
          ) : design.layout === "Stage" ? (
            <div className="p-5 text-center">
              <p className={cn(eventDisplayClass, headlineCase, "text-4xl")}>{title}</p>
              {design.tagline && <p className="mt-1.5 text-xs text-muted-foreground">{design.tagline}</p>}
              <div className={cn("relative mt-4 aspect-[16/8] overflow-hidden", surfaces.heroFrame)}>
                {visual}
                <OrnamentCorners ornament={design.ornamentStyle} />
              </div>
            </div>
          ) : design.layout === "Split" ? (
            <div className={cn("grid min-h-60", viewport === "desktop" ? "grid-cols-2" : "grid-cols-1")}>
              <div className="relative flex flex-col justify-end p-5">
                <OrnamentCorners ornament={design.ornamentStyle} />
                <p className={cn(eventDisplayClass, headlineCase, "text-3xl")}>{title}</p>
                {design.tagline && <p className="mt-2 text-xs text-muted-foreground">{design.tagline}</p>}
              </div>
              <div className="min-h-36 border-t-2 border-border-strong sm:border-t-0 sm:border-l-2">{visual}</div>
            </div>
          ) : design.layout === "Editorial" ? (
            <div className="p-5">
              <p className={cn(eventDisplayClass, headlineCase, "text-4xl")}>{title}</p>
              {design.tagline && <p className="mt-2 text-xs text-muted-foreground">{design.tagline}</p>}
              <div className={cn("relative mt-4 aspect-[21/9] overflow-hidden", surfaces.heroFrame)}>
                {visual}
                <OrnamentCorners ornament={design.ornamentStyle} />
              </div>
            </div>
          ) : (
            <div className={cn("grid gap-4 p-5", viewport === "desktop" ? "grid-cols-[2fr_3fr]" : "grid-cols-1")}>
              <div className={cn("relative aspect-[4/3] overflow-hidden", surfaces.heroFrame)}>
                {visual}
                <OrnamentCorners ornament={design.ornamentStyle} />
              </div>
              <div className="self-end">
                <p className={cn(eventDisplayClass, headlineCase, "text-3xl")}>{title}</p>
                {design.tagline && <p className="mt-2 text-xs text-muted-foreground">{design.tagline}</p>}
              </div>
            </div>
          )}

          <div className={cn("p-4", surfaces.divider)}>
            <div className={cn("flex items-center justify-between p-3.5", surfaces.card)}>
              <div>
                <p className="font-display text-base font-extrabold">
                  {mode === "organization" ? t("studio.designer.previewOrgSample") : t("studio.designer.previewEventSample")}
                </p>
                <p className="font-mono text-[10px] text-muted-foreground uppercase">
                  {mode === "organization"
                    ? t("studio.designer.previewOrgMeta", { style: design.eventListStyle })
                    : t("studio.designer.previewEventMeta")}
                </p>
              </div>
              <span className={cn("px-3 py-1 text-xs font-bold", surfaces.cta)}>
                {mode === "organization" ? t("studio.designer.previewView") : t("studio.designer.previewAdd")}
              </span>
            </div>
          </div>
        </div>
      </div>
    </div>
  )
}

export function PageDesigner({
  mode,
  title,
  design,
  onChange,
  event,
  paletteOk
}: {
  mode: "event" | "organization"
  title: string
  design: OrganizationDesignState
  onChange: (patch: Partial<OrganizationDesignState>) => void
  event?: EventDetail
  paletteOk: boolean
}) {
  const { t } = useI18n()
  const [category, setCategory] = useState<"All" | TemplateCategory>("All")
  const org = useCurrentOrg()

  const set = onChange
  const visibleTemplates = category === "All" ? templates : templates.filter((t) => t.category === category)

  const lightRatio = design.usePalette ? contrastRatio(design.backgroundColor, design.foregroundColor) : null
  const darkRatio = design.usePalette && design.useDarkPalette ? contrastRatio(design.darkBackgroundColor, design.darkForegroundColor) : null

  const applyOrgTheme = () => {
    if (!org) return
    set({
      layout: org.layout,
      typeface: org.typeface,
      texture: org.texture,
      surfaceStyle: org.surfaceStyle,
      cornerStyle: org.cornerStyle,
      ornamentStyle: org.ornamentStyle,
      headlineStyle: org.headlineStyle,
      accentColor: org.accentColor ?? "#D7FF3C",
      backgroundColor: org.backgroundColor ?? "#F4EFE4",
      foregroundColor: org.foregroundColor ?? "#121210",
      usePalette: Boolean(org.backgroundColor && org.foregroundColor),
      darkAccentColor: org.darkAccentColor ?? org.accentColor ?? "#D7FF3C",
      darkBackgroundColor: org.darkBackgroundColor ?? "#121210",
      darkForegroundColor: org.darkForegroundColor ?? "#F4EFE4",
      useDarkPalette: Boolean(org.darkBackgroundColor && org.darkForegroundColor)
    })
  }

  const autoDeriveDark = () => {
    const derived = deriveCounterpartPalette(
      { backgroundColor: design.backgroundColor, foregroundColor: design.foregroundColor, accentColor: design.accentColor },
      "dark"
    )
    set({
      useDarkPalette: true,
      darkBackgroundColor: derived.backgroundColor,
      darkForegroundColor: derived.foregroundColor,
      darkAccentColor: derived.accentColor
    })
  }

  const autoDeriveLight = () => {
    const derived = deriveCounterpartPalette(
      { backgroundColor: design.darkBackgroundColor, foregroundColor: design.darkForegroundColor, accentColor: design.darkAccentColor },
      "light"
    )
    set({
      usePalette: true,
      backgroundColor: derived.backgroundColor,
      foregroundColor: derived.foregroundColor,
      accentColor: derived.accentColor
    })
  }

  return (
    <div className="space-y-8">
      <div>
        <div className="mb-3 flex flex-wrap items-center justify-between gap-2">
          <div className="flex flex-wrap gap-1.5" role="tablist" aria-label={t("studio.designer.presetCategories")}>
            {categories.map((cat) => (
              <button
                key={cat.value}
                type="button"
                role="tab"
                aria-selected={category === cat.value}
                onClick={() => setCategory(cat.value)}
                className={cn(
                  "rounded-full border-2 px-3 py-1 font-mono text-[11px] font-semibold tracking-wider uppercase transition-colors",
                  category === cat.value ? "border-border-strong bg-foreground text-background" : "border-border text-muted-foreground hover:border-border-strong"
                )}
              >
                {t(cat.labelKey)}
              </button>
            ))}
          </div>
          {mode === "event" && org && (
            <Button type="button" variant="outline" size="sm" onClick={applyOrgTheme}>
              <Copy className="size-3.5" /> {t("studio.designer.matchOrgTheme", { org: org.name })}
            </Button>
          )}
        </div>

        <div className="grid gap-2.5 sm:grid-cols-2 xl:grid-cols-3">
          {visibleTemplates.map((tpl) => {
            const nameKey = `studio.designer.templates.${tpl.id}.name` as TranslationKey
            const moodKey = `studio.designer.templates.${tpl.id}.mood` as TranslationKey
            return (
              <button
                key={tpl.id}
                type="button"
                onClick={() =>
                  set({
                    ...tpl.design,
                    useDarkPalette: tpl.design.usePalette
                  })
                }
                className="group flex items-center gap-3 rounded-md border-2 border-border p-3 text-left transition-colors hover:border-border-strong"
              >
                <span className="grid h-11 w-14 shrink-0 grid-cols-2 overflow-hidden rounded border-2 border-border-strong" aria-hidden>
                  <span className="flex flex-col">
                    <span className="flex-1" style={{ background: tpl.design.usePalette ? tpl.design.backgroundColor : "#f4efe4" }} />
                    <span className="h-2.5" style={{ background: tpl.design.accentColor }} />
                  </span>
                  <span className="flex flex-col border-l border-border-strong">
                    <span className="flex-1" style={{ background: tpl.design.usePalette ? tpl.design.darkBackgroundColor : "#141412" }} />
                    <span className="h-2.5" style={{ background: tpl.design.darkAccentColor }} />
                  </span>
                </span>
                <span className="min-w-0">
                  <span className="block truncate text-sm font-bold">{t(nameKey)}</span>
                  <span className="block truncate text-xs text-muted-foreground">{t(moodKey)}</span>
                </span>
              </button>
            )
          })}
        </div>
      </div>

      <div className="grid gap-8 xl:grid-cols-[minmax(0,1.05fr)_minmax(0,1fr)]">
        <div className="space-y-6">
          <fieldset>
            <legend className="label-micro mb-2">{t("studio.designer.layoutHeading")}</legend>
            <div className="grid grid-cols-2 gap-2">
              {layouts.map((l) => (
                <Choice key={l.value} value={l.value} current={design.layout} onPick={(v) => set({ layout: v })} className="flex items-center gap-2.5">
                  <LayoutDiagram layout={l.value} />
                  <span className="min-w-0">
                    <span className="block truncate font-bold">{t(l.labelKey)}</span>
                    <span className="block truncate text-[11px] opacity-70">{t(l.hintKey)}</span>
                  </span>
                </Choice>
              ))}
            </div>
          </fieldset>

          <fieldset>
            <legend className="label-micro mb-2">{t("studio.designer.typefaceHeading")}</legend>
            <div className="grid grid-cols-2 gap-2 sm:grid-cols-4">
              {typefaces.map((tf) => (
                <Choice key={tf.value} value={tf.value} current={design.typeface} onPick={(v) => set({ typeface: v })}>
                  <span className="block text-base leading-tight font-bold" style={{ fontFamily: tf.sampleFamily }}>
                    Aa
                  </span>
                  <span className="mt-0.5 block text-xs">{t(tf.labelKey)}</span>
                </Choice>
              ))}
            </div>
          </fieldset>

          <div className="grid gap-5 sm:grid-cols-2">
            <fieldset>
              <legend className="label-micro mb-2">{t("studio.designer.headlineHeading")}</legend>
              <div className="grid grid-cols-3 gap-2">
                {headlineStyles.map((h) => (
                  <Choice key={h.value} value={h.value} current={design.headlineStyle} onPick={(v) => set({ headlineStyle: v })}>
                    <span className={cn("block text-center text-xs font-bold", h.value === "Italic" && "italic")}>{t(h.labelKey)}</span>
                  </Choice>
                ))}
              </div>
            </fieldset>

            <fieldset>
              <legend className="label-micro mb-2">{t("studio.designer.cornerHeading")}</legend>
              <div className="grid grid-cols-4 gap-2">
                {cornerStyles.map((c) => (
                  <Choice key={c.value} value={c.value} current={design.cornerStyle} onPick={(v) => set({ cornerStyle: v })}>
                    <span className="block text-center text-xs font-bold">{t(c.labelKey)}</span>
                  </Choice>
                ))}
              </div>
            </fieldset>
          </div>

          <fieldset>
            <legend className="label-micro mb-2">{t("studio.designer.surfaceHeading")}</legend>
            <div className="grid grid-cols-3 gap-2 sm:grid-cols-5">
              {surfaceStyles.map((s) => (
                <Choice key={s.value} value={s.value} current={design.surfaceStyle} onPick={(v) => set({ surfaceStyle: v })}>
                  <span className="block text-center text-xs font-bold">{t(s.labelKey)}</span>
                </Choice>
              ))}
            </div>
          </fieldset>

          <div className="grid gap-5 sm:grid-cols-2">
            <fieldset>
              <legend className="label-micro mb-2">{t("studio.designer.textureHeading")}</legend>
              <div className="grid grid-cols-4 gap-1.5">
                {textures.map((tex) => (
                  <Choice key={tex} value={tex} current={design.texture} onPick={(v) => set({ texture: v })} className="px-2 py-1.5 text-center text-xs">
                    {t(`studio.designer.textures.${tex}` as TranslationKey)}
                  </Choice>
                ))}
              </div>
            </fieldset>

            <fieldset>
              <legend className="label-micro mb-2">{t("studio.designer.ornamentHeading")}</legend>
              <div className="grid grid-cols-3 gap-1.5">
                {ornaments.map((o) => (
                  <Choice key={o} value={o} current={design.ornamentStyle} onPick={(v) => set({ ornamentStyle: v })} className="px-2 py-1.5 text-center text-xs">
                    {t(`studio.designer.ornaments.${o}` as TranslationKey)}
                  </Choice>
                ))}
              </div>
            </fieldset>
          </div>

          {mode === "organization" && (
            <fieldset>
              <legend className="label-micro mb-2">{t("studio.designer.eventListHeading")}</legend>
              <div className="grid gap-2 sm:grid-cols-3">
                {eventListStyles.map((s) => (
                  <Choice key={s.value} value={s.value} current={design.eventListStyle} onPick={(v) => set({ eventListStyle: v })}>
                    <span className="block font-bold">{t(s.labelKey)}</span>
                    <span className="block text-xs opacity-70">{t(s.hintKey)}</span>
                  </Choice>
                ))}
              </div>
            </fieldset>
          )}

          <fieldset className="space-y-4 rounded-lg border-2 border-border p-4">
            <legend className="label-micro px-1">{t("studio.designer.palettesHeading")}</legend>
            <label className="flex cursor-pointer items-center gap-2 text-sm font-medium">
              <input type="checkbox" checked={design.usePalette} onChange={(e) => set({ usePalette: e.target.checked })} className="size-4" />
              {t("studio.designer.useCustomPalette")}
            </label>

            {!design.usePalette ? (
              <ColorField id="accent-only" label={t("studio.designer.accentColorLabel")} value={design.accentColor} onChange={(v) => set({ accentColor: v })} />
            ) : (
              <div className="space-y-4">
                <div className="space-y-3 rounded-md border border-border bg-muted/30 p-3">
                  <div className="flex flex-wrap items-center justify-between gap-2">
                    <span className="flex items-center gap-1.5 font-mono text-xs font-bold uppercase">
                      <Sun className="size-3.5" /> {t("studio.designer.lightModeHeading")}
                    </span>
                    <Button type="button" variant="outline" size="xs" onClick={autoDeriveDark}>
                      <Wand2 className="size-3" /> {t("studio.designer.autoDeriveDark")}
                    </Button>
                  </div>
                  <div className="grid gap-3 sm:grid-cols-3">
                    <ColorField id="light-bg" label={t("studio.designer.bgLabel")} value={design.backgroundColor} onChange={(v) => set({ backgroundColor: v })} />
                    <ColorField id="light-fg" label={t("studio.designer.fgLabel")} value={design.foregroundColor} onChange={(v) => set({ foregroundColor: v })} />
                    <ColorField id="light-acc" label={t("studio.designer.accentLabel")} value={design.accentColor} onChange={(v) => set({ accentColor: v })} />
                    <ContrastReadout ratio={lightRatio} mode="Light" />
                  </div>
                </div>

                <div className="space-y-3 rounded-md border border-border bg-muted/30 p-3">
                  <div className="flex flex-wrap items-center justify-between gap-2">
                    <label className="flex cursor-pointer items-center gap-2 font-mono text-xs font-bold uppercase">
                      <input
                        type="checkbox"
                        checked={design.useDarkPalette}
                        onChange={(e) => set({ useDarkPalette: e.target.checked })}
                        className="size-3.5"
                      />
                      <Moon className="size-3.5" /> {t("studio.designer.customDarkToggle")}
                    </label>
                    <Button type="button" variant="outline" size="xs" onClick={autoDeriveLight}>
                      <Sparkles className="size-3" /> {t("studio.designer.autoDeriveLight")}
                    </Button>
                  </div>
                  {design.useDarkPalette ? (
                    <div className="grid gap-3 sm:grid-cols-3">
                      <ColorField id="dark-bg" label={t("studio.designer.darkBgLabel")} value={design.darkBackgroundColor} onChange={(v) => set({ darkBackgroundColor: v })} />
                      <ColorField id="dark-fg" label={t("studio.designer.darkFgLabel")} value={design.darkForegroundColor} onChange={(v) => set({ darkForegroundColor: v })} />
                      <ColorField id="dark-acc" label={t("studio.designer.darkAccentLabel")} value={design.darkAccentColor} onChange={(v) => set({ darkAccentColor: v })} />
                      <ContrastReadout ratio={darkRatio} mode="Dark" />
                    </div>
                  ) : (
                    <p className="text-xs text-muted-foreground">
                      {t("studio.designer.darkAutoHint")}
                    </p>
                  )}
                </div>
              </div>
            )}

            {!paletteOk && (
              <p className="text-xs font-semibold text-destructive">{t("studio.designer.contrastBlockWarning")}</p>
            )}
          </fieldset>

          <div className="space-y-4">
            <div className="space-y-1.5">
              <Label htmlFor="designer-tagline">{t("studio.designer.taglineLabel")}</Label>
              <Input
                id="designer-tagline"
                maxLength={140}
                value={design.tagline}
                onChange={(e) => set({ tagline: e.target.value })}
                placeholder={mode === "organization" ? t("studio.designer.taglinePlaceholderOrg") : t("studio.designer.taglinePlaceholderEvent")}
              />
            </div>
            <div className="space-y-1.5">
              <Label htmlFor="designer-hero">{t("studio.designer.heroLabel")}</Label>
              <Input
                id="designer-hero"
                value={design.heroBannerUrl}
                onChange={(e) => set({ heroBannerUrl: e.target.value })}
                placeholder="https://…/hero.jpg"
              />
              {mode === "event" && (
                <p className="text-xs text-muted-foreground">{t("studio.designer.heroMediaHint")}</p>
              )}
            </div>

            {mode === "organization" && (
              <div className="grid gap-4 sm:grid-cols-2">
                <div className="space-y-1.5">
                  <Label htmlFor="org-logo">{t("studio.designer.logoLabel")}</Label>
                  <Input id="org-logo" value={design.logoUrl} onChange={(e) => set({ logoUrl: e.target.value })} placeholder="https://…/crest.png" />
                </div>
                <div className="space-y-1.5">
                  <Label htmlFor="org-location">{t("studio.designer.locationLabel")}</Label>
                  <Input
                    id="org-location"
                    maxLength={120}
                    value={design.location}
                    onChange={(e) => set({ location: e.target.value })}
                    placeholder={t("studio.designer.locationPlaceholder")}
                  />
                </div>
                <div className="space-y-1.5 sm:col-span-2">
                  <Label htmlFor="org-website">{t("studio.designer.websiteLabel")}</Label>
                  <Input
                    id="org-website"
                    value={design.websiteUrl}
                    onChange={(e) => set({ websiteUrl: e.target.value })}
                    placeholder="https://your-organization.com"
                  />
                </div>
              </div>
            )}
          </div>
        </div>

        <div className="xl:sticky xl:top-6 xl:self-start">
          <LivePreview mode={mode} title={title} design={design} event={event} />
        </div>
      </div>
    </div>
  )
}
