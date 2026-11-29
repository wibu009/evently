import { useEffect, useState } from "react"
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { toast } from "sonner"
import { Check, Gift, ImagePlus, MapPin, Plus, Save, Sparkles, Star, Trash2, TriangleAlert } from "lucide-react"

import { eventDisplayClass, eventThemeStyle, TextureOverlay } from "@/features/catalog/event-theme"
import { MediaFrame } from "@/features/catalog/event-media"
import type { EventDetail, PageLayout, PageTexture, PageTypeface, TicketPerk, TicketTypeResponse } from "@/features/catalog"
import { Button } from "@/shared/ui/button"
import { Input } from "@/shared/ui/input"
import { Label } from "@/shared/ui/label"
import { Textarea } from "@/shared/ui/textarea"
import { errorMessage } from "@/shared/lib/http"
import { formatDateTimeInput, formatMoney, normalizeDateTimeInput } from "@/shared/lib/format"
import { cn } from "@/shared/lib/utils"
import { categoriesApi, studioEventsApi, studioTiersApi, type PerkBody } from "../../api"
import { contrastRatio, isHex, templates, type DesignState } from "./design"
import { exceedsPlan, TierPlanHint, useSalesAllowance } from "../../sales-plan"

export function Section({ title, description, children, actions }: { title: string; description?: string; children: React.ReactNode; actions?: React.ReactNode }) {
  return (
    <section className="rounded-lg border-2 border-border-strong bg-card p-5 sm:p-6">
      <div className="mb-5 flex flex-wrap items-start justify-between gap-3">
        <div>
          <h2 className="font-display text-2xl font-extrabold tracking-tight">{title}</h2>
          {description && <p className="mt-1 max-w-2xl text-sm text-muted-foreground">{description}</p>}
        </div>
        {actions}
      </div>
      {children}
    </section>
  )
}

function useEventMutation<TVariables>(eventId: string, fn: (vars: TVariables) => Promise<unknown>, success: string) {
  const queryClient = useQueryClient()
  return useMutation({
    mutationFn: fn,
    onSuccess: () => {
      toast.success(success)
      void queryClient.invalidateQueries({ queryKey: ["studio-event", eventId] })
      void queryClient.invalidateQueries({ queryKey: ["org-events"] })
    },
    onError: (error) => toast.error(errorMessage(error))
  })
}

/* ------------------------------------------------------------------ basics */

export interface BasicsValue {
  title: string
  categoryId: string
  description: string
  location: string
  startAtUtc: string
  endAtUtc: string
}

export function BasicsForm({
  initial,
  submitLabel,
  busy,
  onSubmit
}: {
  initial: BasicsValue
  submitLabel: string
  busy: boolean
  onSubmit: (value: BasicsValue) => void
}) {
  const [value, setValue] = useState(initial)
  const categories = useQuery({ queryKey: ["categories"], queryFn: ({ signal }) => categoriesApi.list(signal), staleTime: 5 * 60_000 })
  const set = (patch: Partial<BasicsValue>) => setValue((v) => ({ ...v, ...patch }))
  const valid = value.title.trim() && value.categoryId && value.description.trim() && value.location.trim() && value.startAtUtc

  useEffect(() => setValue(initial), [initial])

  return (
    <form
      className="grid gap-5 sm:grid-cols-2"
      onSubmit={(e) => {
        e.preventDefault()
        if (valid) onSubmit(value)
      }}
    >
      <div className="space-y-1.5 sm:col-span-2">
        <Label htmlFor="ev-title">Title</Label>
        <Input id="ev-title" value={value.title} maxLength={200} onChange={(e) => set({ title: e.target.value })} placeholder="Neon Nights: Closing Party" />
      </div>
      <div className="space-y-1.5">
        <Label htmlFor="ev-category">Category</Label>
        <select
          id="ev-category"
          value={value.categoryId}
          onChange={(e) => set({ categoryId: e.target.value })}
          className="h-10 w-full rounded-md border-2 border-input bg-background px-3 text-sm"
        >
          <option value="">Choose…</option>
          {categories.data?.filter((c) => !c.isArchived).map((c) => (
            <option key={c.id} value={c.id}>
              {c.name}
            </option>
          ))}
        </select>
      </div>
      <div className="space-y-1.5">
        <Label htmlFor="ev-location">Address</Label>
        <Input id="ev-location" value={value.location} onChange={(e) => set({ location: e.target.value })} placeholder="Warehouse 9, 12 Dock Road, Lisbon" />
      </div>
      <div className="space-y-1.5">
        <Label htmlFor="ev-start">Starts</Label>
        <Input id="ev-start" type="datetime-local" value={value.startAtUtc ? formatDateTimeInput(value.startAtUtc) : ""} onChange={(e) => set({ startAtUtc: e.target.value ? normalizeDateTimeInput(e.target.value) : "" })} />
      </div>
      <div className="space-y-1.5">
        <Label htmlFor="ev-end">Ends (optional)</Label>
        <Input id="ev-end" type="datetime-local" value={value.endAtUtc ? formatDateTimeInput(value.endAtUtc) : ""} onChange={(e) => set({ endAtUtc: e.target.value ? normalizeDateTimeInput(e.target.value) : "" })} />
      </div>
      <div className="space-y-1.5 sm:col-span-2">
        <Label htmlFor="ev-description">Description</Label>
        <Textarea id="ev-description" rows={6} value={value.description} onChange={(e) => set({ description: e.target.value })} placeholder="Lineup, set times, what to expect, age policy…" />
      </div>
      <div className="sm:col-span-2">
        <Button type="submit" variant="volt" disabled={busy || !valid}>
          <Save /> {busy ? "Saving…" : submitLabel}
        </Button>
      </div>
    </form>
  )
}

/* ------------------------------------------------------------------ design */

const layouts: { value: PageLayout; label: string; hint: string }[] = [
  { value: "Poster", label: "Poster", hint: "Poster beside the facts" },
  { value: "Cinematic", label: "Cinematic", hint: "Full-bleed image or video" },
  { value: "Editorial", label: "Editorial", hint: "Huge headline, wide photo" },
  { value: "Split", label: "Split", hint: "Colour half, media half" }
]
const typefaces: PageTypeface[] = ["Grotesk", "Condensed", "Serif", "Mono"]
const textures: PageTexture[] = ["Grain", "Halftone", "Grid", "None"]

function designFrom(event: EventDetail): DesignState {
  return {
    layout: event.layout,
    typeface: event.typeface,
    texture: event.texture,
    accentColor: event.accentColor ?? "#d7ff3c",
    backgroundColor: event.backgroundColor ?? "#121210",
    foregroundColor: event.foregroundColor ?? "#f4efe4",
    usePalette: Boolean(event.backgroundColor && event.foregroundColor),
    tagline: event.tagline ?? "",
    heroBannerUrl: event.heroBannerUrl ?? ""
  }
}

function Choice<T extends string>({ value, current, onPick, children }: { value: T; current: T; onPick: (v: T) => void; children: React.ReactNode }) {
  return (
    <button
      type="button"
      aria-pressed={current === value}
      onClick={() => onPick(value)}
      className={cn("rounded-md border-2 px-3 py-2 text-left text-sm transition-colors", current === value ? "border-border-strong bg-foreground text-background" : "border-border hover:border-border-strong")}
    >
      {children}
    </button>
  )
}

function ColorField({ id, label, value, onChange }: { id: string; label: string; value: string; onChange: (v: string) => void }) {
  return (
    <div className="space-y-1.5">
      <Label htmlFor={id}>{label}</Label>
      <div className="flex items-center gap-2">
        <input id={`${id}-picker`} type="color" aria-label={`${label} picker`} value={isHex(value) ? value : "#000000"} onChange={(e) => onChange(e.target.value)} className="h-10 w-12 cursor-pointer rounded-md border-2 border-input bg-transparent" />
        <Input id={id} value={value} onChange={(e) => onChange(e.target.value)} className="font-mono uppercase" maxLength={7} />
      </div>
    </div>
  )
}

/** A miniature of the public page, rendered with the same theme code the storefront uses. */
function LivePreview({ event, design }: { event: EventDetail; design: DesignState }) {
  const preview: EventDetail = {
    ...event,
    layout: design.layout,
    typeface: design.typeface,
    texture: design.texture,
    accentColor: design.accentColor,
    backgroundColor: design.usePalette ? design.backgroundColor : null,
    foregroundColor: design.usePalette ? design.foregroundColor : null,
    tagline: design.tagline || null
  }
  const media = design.heroBannerUrl || event.images.find((m) => m.kind === "Image")?.imageUrl
  const lead = event.images.find((m) => m.kind === "Video")
  const visual =
    design.layout === "Cinematic" && lead ? (
      <MediaFrame media={lead} autoPlay className="h-full w-full" />
    ) : media ? (
      <img src={media} alt="" className="h-full w-full object-cover" />
    ) : (
      <div className="h-full w-full" style={{ background: design.accentColor }} />
    )

  return (
    <div style={eventThemeStyle(preview)} className="relative isolate overflow-hidden rounded-lg border-2 border-border-strong bg-background text-foreground">
      <TextureOverlay texture={preview.texture} className="-z-10" />
      <div className="pointer-events-none origin-top-left select-none" aria-hidden>
        {design.layout === "Cinematic" ? (
          <div className="relative h-72">
            <div className="absolute inset-0">{visual}</div>
            <div className="absolute inset-0 bg-gradient-to-t from-black/85 to-transparent" />
            <div className="absolute inset-x-0 bottom-0 p-5 text-paper">
              <p className={cn(eventDisplayClass, "text-4xl uppercase")}>{event.title}</p>
              {preview.tagline && <p className="mt-2 text-sm opacity-80">{preview.tagline}</p>}
            </div>
          </div>
        ) : design.layout === "Split" ? (
          <div className="grid h-72 grid-cols-2">
            <div className="flex flex-col justify-end p-5">
              <p className={cn(eventDisplayClass, "text-3xl uppercase")}>{event.title}</p>
              {preview.tagline && <p className="mt-2 text-xs text-muted-foreground">{preview.tagline}</p>}
            </div>
            <div className="border-l-2 border-border-strong">{visual}</div>
          </div>
        ) : design.layout === "Editorial" ? (
          <div className="p-5">
            <p className={cn(eventDisplayClass, "text-5xl uppercase")}>{event.title}</p>
            {preview.tagline && <p className="mt-2 text-sm text-muted-foreground">{preview.tagline}</p>}
            <div className="mt-4 aspect-[21/9] overflow-hidden rounded-md border-2 border-border-strong">{visual}</div>
          </div>
        ) : (
          <div className="grid grid-cols-[2fr_3fr] gap-4 p-5">
            <div className="aspect-[4/5] overflow-hidden rounded-md border-2 border-border-strong">{visual}</div>
            <div className="self-end">
              <p className={cn(eventDisplayClass, "text-3xl uppercase")}>{event.title}</p>
              {preview.tagline && <p className="mt-2 text-xs text-muted-foreground">{preview.tagline}</p>}
            </div>
          </div>
        )}
        <div className="border-t-2 border-border-strong p-5">
          <div className="ticket-edge flex items-center justify-between bg-card p-4">
            <span className="font-display text-lg font-extrabold">General admission</span>
            <span className="rounded-md border-2 border-ink bg-volt px-3 py-1 text-xs font-bold text-volt-ink">Add</span>
          </div>
        </div>
      </div>
    </div>
  )
}

export function DesignSection({ event }: { event: EventDetail }) {
  const [design, setDesign] = useState(() => designFrom(event))
  useEffect(() => setDesign(designFrom(event)), [event])
  const set = (patch: Partial<DesignState>) => setDesign((d) => ({ ...d, ...patch }))
  const ratio = design.usePalette ? contrastRatio(design.backgroundColor, design.foregroundColor) : null
  const paletteOk = !design.usePalette || (ratio !== null && ratio >= 4.5)

  const save = useEventMutation(
    event.id,
    () =>
      studioEventsApi.updateAppearance(event.id, {
        layout: design.layout,
        typeface: design.typeface,
        texture: design.texture,
        accentColor: isHex(design.accentColor) ? design.accentColor : null,
        backgroundColor: design.usePalette ? design.backgroundColor : null,
        foregroundColor: design.usePalette ? design.foregroundColor : null,
        tagline: design.tagline.trim() || null,
        heroBannerUrl: design.heroBannerUrl.trim() || null
      }),
    "Page design saved"
  )

  return (
    <Section
      title="Page design"
      description="Start from a template, then change anything. Fans see exactly this on your event page."
      actions={
        <Button variant="volt" disabled={save.isPending || !paletteOk} onClick={() => save.mutate(undefined)}>
          <Save /> {save.isPending ? "Saving…" : "Save design"}
        </Button>
      }
    >
      <div className="mb-6 grid gap-2 sm:grid-cols-2 xl:grid-cols-3">
        {templates.map((t) => (
          <button
            key={t.id}
            type="button"
            onClick={() => set(t.design)}
            className="group flex items-center gap-3 rounded-md border-2 border-border p-3 text-left hover:border-border-strong"
          >
            <span className="flex h-10 w-14 shrink-0 overflow-hidden rounded border-2 border-border-strong" aria-hidden>
              <span className="w-2/3" style={{ background: t.design.usePalette ? t.design.backgroundColor : "#f4efe4" }} />
              <span className="w-1/3" style={{ background: t.design.accentColor }} />
            </span>
            <span className="min-w-0">
              <span className="block truncate text-sm font-bold">{t.name}</span>
              <span className="block truncate text-xs text-muted-foreground">{t.mood}</span>
            </span>
          </button>
        ))}
      </div>

      <div className="grid gap-8 xl:grid-cols-[minmax(0,1fr)_minmax(0,1.1fr)]">
        <div className="space-y-6">
          <fieldset>
            <legend className="label-micro mb-2">Layout</legend>
            <div className="grid grid-cols-2 gap-2">
              {layouts.map((l) => (
                <Choice key={l.value} value={l.value} current={design.layout} onPick={(v) => set({ layout: v })}>
                  <span className="block font-bold">{l.label}</span>
                  <span className="block text-xs opacity-70">{l.hint}</span>
                </Choice>
              ))}
            </div>
          </fieldset>
          <fieldset>
            <legend className="label-micro mb-2">Headline type</legend>
            <div className="grid grid-cols-4 gap-2">
              {typefaces.map((t) => (
                <Choice key={t} value={t} current={design.typeface} onPick={(v) => set({ typeface: v })}>
                  {t}
                </Choice>
              ))}
            </div>
          </fieldset>
          <fieldset>
            <legend className="label-micro mb-2">Texture</legend>
            <div className="grid grid-cols-4 gap-2">
              {textures.map((t) => (
                <Choice key={t} value={t} current={design.texture} onPick={(v) => set({ texture: v })}>
                  {t}
                </Choice>
              ))}
            </div>
          </fieldset>

          <fieldset className="space-y-3">
            <legend className="label-micro mb-2">Colours</legend>
            <ColorField id="accent" label="Accent" value={design.accentColor} onChange={(v) => set({ accentColor: v })} />
            <label className="flex items-center gap-2 text-sm font-medium">
              <input type="checkbox" checked={design.usePalette} onChange={(e) => set({ usePalette: e.target.checked })} className="size-4" />
              Paint the whole page in my own colours
            </label>
            {design.usePalette && (
              <div className="grid gap-3 sm:grid-cols-2">
                <ColorField id="bg" label="Background" value={design.backgroundColor} onChange={(v) => set({ backgroundColor: v })} />
                <ColorField id="fg" label="Text" value={design.foregroundColor} onChange={(v) => set({ foregroundColor: v })} />
                <p className={cn("flex items-center gap-1.5 text-xs font-semibold sm:col-span-2", paletteOk ? "text-success" : "text-destructive")}>
                  {paletteOk ? <Check className="size-3.5" /> : <TriangleAlert className="size-3.5" />}
                  Contrast {ratio ? ratio.toFixed(1) : "?"}:1 — {paletteOk ? "readable for everyone (WCAG AA)" : "needs at least 4.5:1 so text stays readable"}
                </p>
              </div>
            )}
          </fieldset>

          <div className="space-y-1.5">
            <Label htmlFor="tagline">Tagline</Label>
            <Input id="tagline" maxLength={140} value={design.tagline} onChange={(e) => set({ tagline: e.target.value })} placeholder="Six hours. Three rooms. No phones on the floor." />
          </div>
          <div className="space-y-1.5">
            <Label htmlFor="hero">Hero image URL</Label>
            <Input id="hero" value={design.heroBannerUrl} onChange={(e) => set({ heroBannerUrl: e.target.value })} placeholder="https://…/hero.jpg" />
            <p className="text-xs text-muted-foreground">Cinematic layout plays your first video from Media full-screen instead.</p>
          </div>
        </div>

        <div className="xl:sticky xl:top-6 xl:self-start">
          <p className="label-micro mb-2">Live preview</p>
          <LivePreview event={event} design={design} />
        </div>
      </div>
    </Section>
  )
}

/* ------------------------------------------------------------------ media */

export function MediaSection({ event }: { event: EventDetail }) {
  const [url, setUrl] = useState("")
  const [caption, setCaption] = useState("")
  const add = useEventMutation(event.id, () => studioEventsApi.addMedia(event.id, { imageUrl: url.trim(), setAsCover: event.images.length === 0, caption: caption.trim() || null }), "Added to the gallery")
  const remove = useEventMutation(event.id, (imageId: string) => studioEventsApi.removeMedia(event.id, imageId), "Removed")
  const cover = useEventMutation(event.id, (imageId: string) => studioEventsApi.setCover(event.id, imageId), "Cover updated")

  return (
    <Section title="Photos & video" description="Paste links: images, .mp4 files, YouTube or Vimeo. Videos load only when a fan presses play.">
      <form
        className="mb-6 grid gap-3 sm:grid-cols-[2fr_1fr_auto]"
        onSubmit={(e) => {
          e.preventDefault()
          if (url.trim()) {
            add.mutate(undefined, {
              onSuccess: () => {
                setUrl("")
                setCaption("")
              }
            })
          }
        }}
      >
        <Input aria-label="Media URL" value={url} onChange={(e) => setUrl(e.target.value)} placeholder="https://youtu.be/… or https://…/photo.jpg" />
        <Input aria-label="Caption" value={caption} maxLength={200} onChange={(e) => setCaption(e.target.value)} placeholder="Caption (optional)" />
        <Button type="submit" disabled={add.isPending || !url.trim()}>
          <ImagePlus /> Add
        </Button>
      </form>
      {event.images.length === 0 ? (
        <p className="rounded-md border-2 border-dashed p-8 text-center text-sm text-muted-foreground">No media yet. Events with photos sell noticeably better.</p>
      ) : (
        <ul className="grid gap-4 sm:grid-cols-2 xl:grid-cols-3">
          {[...event.images].sort((a, b) => a.displayOrder - b.displayOrder).map((m) => (
            <li key={m.imageId} className="overflow-hidden rounded-lg border-2 border-border-strong">
              <div className="aspect-video bg-muted">
                <MediaFrame media={m} />
              </div>
              <div className="flex items-center justify-between gap-2 p-2">
                <span className="truncate font-mono text-[10px] tracking-wider uppercase">
                  {m.kind}
                  {m.isCover && " · cover"}
                </span>
                <span className="flex gap-1">
                  {m.kind === "Image" && !m.isCover && (
                    <Button variant="ghost" size="icon-sm" aria-label="Use as cover" onClick={() => cover.mutate(m.imageId)}>
                      <Star />
                    </Button>
                  )}
                  <Button variant="ghost" size="icon-sm" aria-label="Remove" onClick={() => remove.mutate(m.imageId)}>
                    <Trash2 />
                  </Button>
                </span>
              </div>
            </li>
          ))}
        </ul>
      )}
    </Section>
  )
}

/* ------------------------------------------------------------------ venue */

/** Accepts "41.15, -8.61", a Google Maps link (…/@41.15,-8.61,17z) or an OpenStreetMap link (#map=17/41.15/-8.61). */
export function parseCoordinates(input: string): { lat: number; lng: number } | null {
  const text = input.trim()
  const patterns = [/@(-?\d+\.\d+),(-?\d+\.\d+)/, /map=\d+\/(-?\d+\.\d+)\/(-?\d+\.\d+)/, /[?&](?:q|ll|query)=(-?\d+\.\d+),(-?\d+\.\d+)/, /^(-?\d+(?:\.\d+)?)\s*,\s*(-?\d+(?:\.\d+)?)$/]
  for (const p of patterns) {
    const m = p.exec(text)
    if (m) {
      const lat = Number(m[1])
      const lng = Number(m[2])
      if (Math.abs(lat) <= 90 && Math.abs(lng) <= 180) return { lat, lng }
    }
  }
  return null
}

export function VenueSectionEditor({ event }: { event: EventDetail }) {
  const [venueName, setVenueName] = useState(event.venueName ?? "")
  const [pin, setPin] = useState(event.latitude !== null && event.longitude !== null ? `${event.latitude}, ${event.longitude}` : "")
  const [mapUrl, setMapUrl] = useState(event.venueMapUrl ?? "")
  const coords = pin.trim() ? parseCoordinates(pin) : null
  const save = useEventMutation(
    event.id,
    () => studioEventsApi.updateVenue(event.id, { venueName: venueName.trim() || null, latitude: coords?.lat ?? null, longitude: coords?.lng ?? null, venueMapUrl: mapUrl.trim() || null }),
    "Venue saved"
  )

  return (
    <Section
      title="Venue & map"
      description="A pin gives fans an OpenStreetMap view and one-tap directions. Upload your floor plan so zones on tickets make sense."
      actions={
        <Button variant="volt" disabled={save.isPending || (pin.trim() !== "" && !coords)} onClick={() => save.mutate(undefined)}>
          <Save /> Save venue
        </Button>
      }
    >
      <div className="grid gap-5 lg:grid-cols-2">
        <div className="space-y-4">
          <div className="space-y-1.5">
            <Label htmlFor="venue-name">Venue name</Label>
            <Input id="venue-name" maxLength={120} value={venueName} onChange={(e) => setVenueName(e.target.value)} placeholder="Warehouse 9" />
          </div>
          <div className="space-y-1.5">
            <Label htmlFor="venue-pin">Map pin</Label>
            <Input id="venue-pin" value={pin} onChange={(e) => setPin(e.target.value)} placeholder="Paste a Google Maps link or “38.7071, -9.1355”" />
            <p className={cn("text-xs", pin.trim() && !coords ? "text-destructive" : "text-muted-foreground")}>
              {pin.trim() ? (coords ? <>Pinned at {coords.lat.toFixed(5)}, {coords.lng.toFixed(5)}</> : "Couldn’t read coordinates from that.") : "Optional, but fans love directions."}
            </p>
          </div>
          <div className="space-y-1.5">
            <Label htmlFor="venue-map">Floor plan image URL</Label>
            <Input id="venue-map" value={mapUrl} onChange={(e) => setMapUrl(e.target.value)} placeholder="https://…/floor-plan.png" />
          </div>
        </div>
        <div className="grid gap-3">
          {coords ? (
            <iframe
              title="Venue preview"
              className="aspect-video w-full rounded-lg border-2 border-border-strong"
              referrerPolicy="no-referrer"
              src={`https://www.openstreetmap.org/export/embed.html?bbox=${coords.lng - 0.006},${coords.lat - 0.004},${coords.lng + 0.006},${coords.lat + 0.004}&layer=mapnik&marker=${coords.lat},${coords.lng}`}
            />
          ) : (
            <div className="dot-grid flex aspect-video items-center justify-center rounded-lg border-2 border-dashed text-sm text-muted-foreground">
              <MapPin className="mr-2 size-4" /> No pin yet
            </div>
          )}
          {mapUrl.trim() && <img src={mapUrl} alt="Floor plan preview" className="max-h-56 w-full rounded-lg border-2 border-border-strong object-contain" />}
        </div>
      </div>
    </Section>
  )
}

/* ------------------------------------------------------------------ tickets */

function TierEditor({ eventId, tier }: { eventId: string; tier: TicketTypeResponse }) {
  const [price, setPrice] = useState(String(tier.price))
  const [color, setColor] = useState(tier.color ?? "")
  const [description, setDescription] = useState(tier.description ?? "")
  const [zone, setZone] = useState(tier.zone ?? "")
  const [compareAt, setCompareAt] = useState(tier.compareAtPrice !== null ? String(tier.compareAtPrice) : "")
  const [maxPerOrder, setMaxPerOrder] = useState(String(tier.maxPerOrder || 10))
  const [perks, setPerks] = useState<TicketPerk[]>(tier.perks)

  const queryClient = useQueryClient()
  const save = useMutation({
    mutationFn: async () => {
      const newPrice = Number(price)
      if (newPrice !== tier.price) await studioTiersApi.updatePrice(tier.ticketTypeId, newPrice)
      if ((color || null) !== tier.color) await studioTiersApi.updateDesign(tier.ticketTypeId, { color: color || null, backgroundImageUrl: tier.backgroundImageUrl })
      const body: PerkBody[] = perks.filter((p) => p.title.trim()).map((p) => ({ kind: p.kind, title: p.title.trim(), detail: p.detail?.trim() || null, imageUrl: p.imageUrl?.trim() || null }))
      await studioTiersApi.updateDetails(tier.ticketTypeId, {
        description: description.trim() || null,
        zone: zone.trim() || null,
        compareAtPrice: compareAt.trim() ? Number(compareAt) : null,
        maxPerOrder: Number(maxPerOrder) || 10,
        perks: body
      })
    },
    onSuccess: () => {
      toast.success(`${tier.name} saved`)
      void queryClient.invalidateQueries({ queryKey: ["studio-event", eventId] })
    },
    onError: (error) => toast.error(errorMessage(error))
  })

  const updatePerk = (i: number, patch: Partial<TicketPerk>) => setPerks((list) => list.map((p, j) => (j === i ? { ...p, ...patch } : p)))

  return (
    <details className="group rounded-lg border-2 border-border-strong bg-background open:shadow-hard-sm">
      {/* Wraps on phones: name + zone on one line, price and counts on the next, never a 4-line sliver. */}
      <summary className="flex cursor-pointer list-none flex-wrap items-center justify-between gap-x-3 gap-y-1.5 p-4">
        <span className="flex min-w-0 flex-wrap items-center gap-x-3 gap-y-1">
          <span className="size-4 shrink-0 rounded-full border-2 border-ink" style={{ background: tier.color ?? "transparent" }} aria-hidden />
          <span className="min-w-0 font-display text-xl leading-tight font-extrabold [overflow-wrap:anywhere]">{tier.name}</span>
          {tier.zone && <span className="font-mono text-[10px] tracking-widest text-muted-foreground uppercase">{tier.zone}</span>}
        </span>
        <span className="font-mono text-xs whitespace-nowrap tabular-nums sm:text-sm">
          {tier.price === 0 ? "Free" : formatMoney(tier.price, tier.currency)} · {tier.quantity} tickets · {tier.perks.length} perks
        </span>
      </summary>
      <div className="grid gap-4 border-t-2 border-dashed border-border p-4 sm:grid-cols-2 xl:grid-cols-4">
        <div className="space-y-1.5">
          <Label>Price ({tier.currency})</Label>
          <Input type="number" min={0} step="0.01" value={price} onChange={(e) => setPrice(e.target.value)} />
        </div>
        <div className="space-y-1.5">
          <Label>Usual price (shows a discount)</Label>
          <Input type="number" min={0} step="0.01" value={compareAt} onChange={(e) => setCompareAt(e.target.value)} placeholder="—" />
        </div>
        <div className="space-y-1.5">
          <Label>Zone / area</Label>
          <Input maxLength={60} value={zone} onChange={(e) => setZone(e.target.value)} placeholder="Floor, Balcony A, Seat row F…" />
        </div>
        <div className="space-y-1.5">
          <Label>Max per order</Label>
          <Input type="number" min={1} max={50} value={maxPerOrder} onChange={(e) => setMaxPerOrder(e.target.value)} />
        </div>
        <div className="space-y-1.5 sm:col-span-2 xl:col-span-3">
          <Label>What’s included</Label>
          <Input maxLength={500} value={description} onChange={(e) => setDescription(e.target.value)} placeholder="Standing, access to all rooms, cloakroom included" />
        </div>
        <div className="space-y-1.5">
          <Label>Ticket colour</Label>
          <Input value={color} onChange={(e) => setColor(e.target.value)} placeholder="#ff5a36" className="font-mono" />
        </div>

        <div className="space-y-3 sm:col-span-2 xl:col-span-4">
          <p className="label-micro">Perks & gifts</p>
          {perks.map((perk, i) => (
            <div key={i} className="grid gap-2 rounded-md border-2 border-border p-3 sm:grid-cols-[auto_1fr_1.4fr_1.2fr_auto]">
              <button
                type="button"
                onClick={() => updatePerk(i, { kind: perk.kind === "Gift" ? "Perk" : "Gift" })}
                className="flex h-10 items-center gap-1.5 rounded-md border-2 border-border-strong px-3 text-xs font-bold uppercase"
                aria-label={`Kind: ${perk.kind}. Click to switch.`}
              >
                {perk.kind === "Gift" ? <Gift className="size-4" /> : <Sparkles className="size-4" />} {perk.kind}
              </button>
              <Input aria-label="Perk title" maxLength={80} value={perk.title} onChange={(e) => updatePerk(i, { title: e.target.value })} placeholder="Fast-lane entry" />
              <Input aria-label="Perk detail" maxLength={280} value={perk.detail ?? ""} onChange={(e) => updatePerk(i, { detail: e.target.value })} placeholder="Skip the main queue at Gate B" />
              <Input aria-label="Perk image URL" value={perk.imageUrl ?? ""} onChange={(e) => updatePerk(i, { imageUrl: e.target.value })} placeholder="Image URL (optional)" />
              <Button type="button" variant="ghost" size="icon" aria-label="Remove perk" onClick={() => setPerks((list) => list.filter((_, j) => j !== i))}>
                <Trash2 />
              </Button>
            </div>
          ))}
          <Button type="button" variant="outline" size="sm" disabled={perks.length >= 12} onClick={() => setPerks((list) => [...list, { kind: "Perk", title: "", detail: null, imageUrl: null }])}>
            <Plus /> Add perk or gift
          </Button>
        </div>

        <div className="sm:col-span-2 xl:col-span-4">
          <Button variant="volt" disabled={save.isPending} onClick={() => save.mutate()}>
            <Save /> {save.isPending ? "Saving…" : `Save ${tier.name}`}
          </Button>
        </div>
      </div>
    </details>
  )
}

export function TicketsSection({ event }: { event: EventDetail }) {
  const [name, setName] = useState("")
  const [price, setPrice] = useState("")
  const [currency, setCurrency] = useState(event.ticketTypes[0]?.currency ?? "USD")
  const [quantity, setQuantity] = useState("")
  const plan = useSalesAllowance(event.organizationId, event.id, currency.toUpperCase())
  const queryClient = useQueryClient()
  const create = useEventMutation(
    event.id,
    () => studioTiersApi.create({ eventId: event.id, name: name.trim(), price: Number(price), currency: currency.toUpperCase(), quantity: Number(quantity) }),
    "Tier added"
  )
  const overPlan = exceedsPlan(plan.data, Number(price), Number(quantity), currency)

  return (
    <Section title="Ticket tiers" description="Each tier is a price, a zone and what’s included.">
      <div className="space-y-3">
        {event.ticketTypes.map((tier) => (
          <TierEditor key={tier.ticketTypeId} eventId={event.id} tier={tier} />
        ))}
      </div>
      <form
        className="mt-5 grid gap-3 rounded-lg border-2 border-dashed border-border p-4 sm:grid-cols-[2fr_1fr_6rem_1fr_auto]"
        onSubmit={(e) => {
          e.preventDefault()
          create.mutate(undefined, {
            onSuccess: () => {
              setName("")
              setPrice("")
              setQuantity("")
              void queryClient.invalidateQueries({ queryKey: ["sales-allowance", event.organizationId] })
            }
          })
        }}
      >
        <Input aria-label="Tier name" value={name} onChange={(e) => setName(e.target.value)} placeholder="Early bird" />
        <Input aria-label="Price" type="number" min={0} step="0.01" value={price} onChange={(e) => setPrice(e.target.value)} placeholder="Price" />
        <Input aria-label="Currency" maxLength={3} value={currency} onChange={(e) => setCurrency(e.target.value)} className="font-mono uppercase" />
        <Input aria-label="Tickets" type="number" min={1} value={quantity} onChange={(e) => setQuantity(e.target.value)} placeholder="How many" />
        <Button type="submit" disabled={create.isPending || !name.trim() || price === "" || !quantity || overPlan}>
          <Plus /> Add tier
        </Button>
      </form>
      <TierPlanHint
        plan={plan.data}
        price={Number(price)}
        quantity={Number(quantity)}
        currency={currency}
        onUseQuantity={(n) => setQuantity(String(n))}
      />
    </Section>
  )
}
