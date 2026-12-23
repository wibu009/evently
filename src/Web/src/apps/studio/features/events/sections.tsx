import { useEffect, useState } from "react"
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { toast } from "sonner"
import { Gift, ImagePlus, MapPin, Plus, Save, Sparkles, Star, Trash2 } from "lucide-react"

import type { EventDetail, TicketPerk, TicketTypeResponse } from "@/shared/events"
import { allowedPolicies, MediaFrame, type RefundPolicy } from "@/shared/events"
import { Button } from "@/shared/ui/button"
import { Input } from "@/shared/ui/input"
import { Label } from "@/shared/ui/label"
import { Textarea } from "@/shared/ui/textarea"
import { errorMessage } from "@/shared/lib/http"
import { CURRENCIES, currencyLabel, currencyStep, isSellablePrice, lowestPrice } from "@/shared/lib/currencies"
import { formatDateTimeInput, formatMoney, normalizeDateTimeInput } from "@/shared/lib/format"
import { safeHttpUrl } from "@/shared/lib/safe-url"
import { useI18n, type TranslationKey } from "@/shared/i18n"
import { cn } from "@/shared/lib/utils"
import { categoriesApi, studioEventsApi, studioTiersApi, type PerkBody } from "../../shared/api"
import { PageDesigner } from "../../shared/page-designer"
import { contrastRatio, isHex, type OrganizationDesignState } from "../../shared/design"
import { exceedsPlan, TierPlanHint, useSalesAllowance } from "../../shared/sales-plan"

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
  const { t } = useI18n()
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
        <Label htmlFor="ev-title">{t("studio.basics.title")}</Label>
        <Input id="ev-title" value={value.title} maxLength={200} onChange={(e) => set({ title: e.target.value })} placeholder={t("studio.basics.titleExample")} />
      </div>
      <div className="space-y-1.5">
        <Label htmlFor="ev-category">{t("studio.basics.category")}</Label>
        <select
          id="ev-category"
          value={value.categoryId}
          onChange={(e) => set({ categoryId: e.target.value })}
          className="h-10 w-full rounded-md border-2 border-input bg-background px-3 text-sm"
        >
          <option value="">{t("studio.basics.choose")}</option>
          {categories.data?.filter((c) => !c.isArchived).map((c) => (
            <option key={c.id} value={c.id}>
              {c.name}
            </option>
          ))}
        </select>
      </div>
      <div className="space-y-1.5">
        <Label htmlFor="ev-location">{t("studio.basics.address")}</Label>
        <Input id="ev-location" value={value.location} onChange={(e) => set({ location: e.target.value })} placeholder={t("studio.basics.addressExample")} />
      </div>
      <div className="space-y-1.5">
        <Label htmlFor="ev-start">{t("studio.basics.starts")}</Label>
        <Input id="ev-start" type="datetime-local" value={value.startAtUtc ? formatDateTimeInput(value.startAtUtc) : ""} onChange={(e) => set({ startAtUtc: e.target.value ? normalizeDateTimeInput(e.target.value) : "" })} />
      </div>
      <div className="space-y-1.5">
        <Label htmlFor="ev-end">{t("studio.basics.ends")}</Label>
        <Input id="ev-end" type="datetime-local" value={value.endAtUtc ? formatDateTimeInput(value.endAtUtc) : ""} onChange={(e) => set({ endAtUtc: e.target.value ? normalizeDateTimeInput(e.target.value) : "" })} />
      </div>
      <div className="space-y-1.5 sm:col-span-2">
        <Label htmlFor="ev-description">{t("studio.basics.description")}</Label>
        <Textarea id="ev-description" rows={6} value={value.description} onChange={(e) => set({ description: e.target.value })} placeholder={t("studio.basics.descriptionExample")} />
      </div>
      <div className="sm:col-span-2">
        <Button type="submit" variant="volt" disabled={busy || !valid}>
          <Save /> {busy ? t("common.saving") : submitLabel}
        </Button>
      </div>
    </form>
  )
}

/* ------------------------------------------------------------------ design */

function designFrom(event: EventDetail): OrganizationDesignState {
  return {
    layout: event.layout,
    typeface: event.typeface,
    texture: event.texture,
    surfaceStyle: event.surfaceStyle,
    cornerStyle: event.cornerStyle,
    ornamentStyle: event.ornamentStyle,
    headlineStyle: event.headlineStyle,
    eventListStyle: "Grid",
    accentColor: event.accentColor ?? "#D7FF3C",
    backgroundColor: event.backgroundColor ?? "#F4EFE4",
    foregroundColor: event.foregroundColor ?? "#121210",
    usePalette: Boolean(event.backgroundColor && event.foregroundColor),
    darkAccentColor: event.darkAccentColor ?? event.accentColor ?? "#D7FF3C",
    darkBackgroundColor: event.darkBackgroundColor ?? "#121210",
    darkForegroundColor: event.darkForegroundColor ?? "#F4EFE4",
    useDarkPalette: Boolean(event.darkBackgroundColor && event.darkForegroundColor),
    tagline: event.tagline ?? "",
    heroBannerUrl: event.heroBannerUrl ?? "",
    logoUrl: "",
    websiteUrl: "",
    location: ""
  }
}

export function DesignSection({ event }: { event: EventDetail }) {
  const { t } = useI18n()
  const [design, setDesign] = useState<OrganizationDesignState>(() => designFrom(event))
  useEffect(() => setDesign(designFrom(event)), [event])
  const set = (patch: Partial<OrganizationDesignState>) => setDesign((d) => ({ ...d, ...patch }))

  const lightRatio = design.usePalette ? contrastRatio(design.backgroundColor, design.foregroundColor) : null
  const darkRatio = design.usePalette && design.useDarkPalette ? contrastRatio(design.darkBackgroundColor, design.darkForegroundColor) : null
  const paletteOk =
    (!design.usePalette || (lightRatio !== null && lightRatio >= 4.5)) &&
    (!design.usePalette || !design.useDarkPalette || (darkRatio !== null && darkRatio >= 4.5))

  const save = useEventMutation(
    event.id,
    () =>
      studioEventsApi.updateAppearance(event.id, {
        layout: design.layout,
        typeface: design.typeface,
        texture: design.texture,
        surfaceStyle: design.surfaceStyle,
        cornerStyle: design.cornerStyle,
        ornamentStyle: design.ornamentStyle,
        headlineStyle: design.headlineStyle,
        accentColor: isHex(design.accentColor) ? design.accentColor : null,
        backgroundColor: design.usePalette ? design.backgroundColor : null,
        foregroundColor: design.usePalette ? design.foregroundColor : null,
        darkAccentColor: design.usePalette && design.useDarkPalette && isHex(design.darkAccentColor) ? design.darkAccentColor : null,
        darkBackgroundColor: design.usePalette && design.useDarkPalette ? design.darkBackgroundColor : null,
        darkForegroundColor: design.usePalette && design.useDarkPalette ? design.darkForegroundColor : null,
        tagline: design.tagline.trim() || null,
        heroBannerUrl: design.heroBannerUrl.trim() || null
      }),
    t("studio.editorDesignSaved")
  )

  return (
    <Section
      title={t("studio.editorPageDesignTitle")}
      description={t("studio.editorPageDesignDesc")}
      actions={
        <Button variant="volt" disabled={save.isPending || !paletteOk} onClick={() => save.mutate(undefined)}>
          <Save /> {save.isPending ? t("common.saving") : t("studio.editorSaveDesign")}
        </Button>
      }
    >
      <PageDesigner mode="event" title={event.title} design={design} onChange={set} event={event} paletteOk={paletteOk} />
    </Section>
  )
}

/* ------------------------------------------------------------------ media */

export function MediaSection({ event }: { event: EventDetail }) {
  const { t } = useI18n()
  const [url, setUrl] = useState("")
  const [caption, setCaption] = useState("")
  const add = useEventMutation(event.id, () => studioEventsApi.addMedia(event.id, { imageUrl: url.trim(), setAsCover: event.images.length === 0, caption: caption.trim() || null }), t("studio.media.added"))
  const remove = useEventMutation(event.id, (imageId: string) => studioEventsApi.removeMedia(event.id, imageId), t("studio.media.removed"))
  const cover = useEventMutation(event.id, (imageId: string) => studioEventsApi.setCover(event.id, imageId), t("studio.media.coverUpdated"))

  return (
    <Section title={t("studio.editor.media")} description={t("studio.media.description")}>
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
        <Input aria-label={t("studio.media.url")} value={url} onChange={(e) => setUrl(e.target.value)} placeholder={t("studio.media.urlExample")} />
        <Input aria-label={t("studio.media.caption")} value={caption} maxLength={200} onChange={(e) => setCaption(e.target.value)} placeholder={t("studio.media.caption")} />
        <Button type="submit" disabled={add.isPending || !url.trim()}>
          <ImagePlus /> {t("common.add")}
        </Button>
      </form>
      {event.images.length === 0 ? (
        <p className="rounded-md border-2 border-dashed p-8 text-center text-sm text-muted-foreground">{t("studio.media.none")}</p>
      ) : (
        <ul className="grid gap-4 sm:grid-cols-2 xl:grid-cols-3">
          {[...event.images].sort((a, b) => a.displayOrder - b.displayOrder).map((m) => (
            <li key={m.imageId} className="overflow-hidden rounded-lg border-2 border-border-strong">
              <div className="aspect-video bg-muted">
                <MediaFrame media={m} />
              </div>
              <div className="flex items-center justify-between gap-2 p-2">
                <span className="truncate font-mono text-[10px] tracking-wider uppercase">
                  {t(m.kind === "Image" ? "studio.media.image" : "studio.media.video")}
                  {m.isCover && ` · ${t("studio.media.cover")}`}
                </span>
                <span className="flex gap-1">
                  {m.kind === "Image" && !m.isCover && (
                    <Button variant="ghost" size="icon-sm" aria-label={t("studio.media.useAsCover")} onClick={() => cover.mutate(m.imageId)}>
                      <Star />
                    </Button>
                  )}
                  <Button variant="ghost" size="icon-sm" aria-label={t("common.remove")} onClick={() => remove.mutate(m.imageId)}>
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
  const { t } = useI18n()
  const [venueName, setVenueName] = useState(event.venueName ?? "")
  const [pin, setPin] = useState(event.latitude !== null && event.longitude !== null ? `${event.latitude}, ${event.longitude}` : "")
  const [mapUrl, setMapUrl] = useState(event.venueMapUrl ?? "")
  const coords = pin.trim() ? parseCoordinates(pin) : null
  const save = useEventMutation(
    event.id,
    () => studioEventsApi.updateVenue(event.id, { venueName: venueName.trim() || null, latitude: coords?.lat ?? null, longitude: coords?.lng ?? null, venueMapUrl: mapUrl.trim() || null }),
    t("studio.venue.saved")
  )

  return (
    <Section
      title={t("studio.venue.title")}
      description={t("studio.venue.description")}
      actions={
        <Button variant="volt" disabled={save.isPending || (pin.trim() !== "" && !coords)} onClick={() => save.mutate(undefined)}>
          <Save /> {t("studio.venue.save")}
        </Button>
      }
    >
      <div className="grid gap-5 lg:grid-cols-2">
        <div className="space-y-4">
          <div className="space-y-1.5">
            <Label htmlFor="venue-name">{t("studio.venue.name")}</Label>
            <Input id="venue-name" maxLength={120} value={venueName} onChange={(e) => setVenueName(e.target.value)} placeholder={t("studio.venue.nameExample")} />
          </div>
          <div className="space-y-1.5">
            <Label htmlFor="venue-pin">{t("studio.venue.pin")}</Label>
            <Input id="venue-pin" value={pin} onChange={(e) => setPin(e.target.value)} placeholder={t("studio.venue.pinExample")} />
            <p className={cn("text-xs", pin.trim() && !coords ? "text-destructive" : "text-muted-foreground")}>
              {pin.trim() ? (coords ? t("studio.venue.pinned", { lat: coords.lat.toFixed(5), lng: coords.lng.toFixed(5) }) : t("studio.venue.unreadable")) : t("studio.venue.pinHint")}
            </p>
          </div>
          <div className="space-y-1.5">
            <Label htmlFor="venue-map">{t("studio.venue.plan")}</Label>
            <Input id="venue-map" value={mapUrl} onChange={(e) => setMapUrl(e.target.value)} placeholder="https://…/floor-plan.png" />
          </div>
        </div>
        <div className="grid gap-3">
          {coords ? (
            <iframe
              title={t("studio.venue.preview")}
              sandbox="allow-scripts allow-same-origin"
              className="aspect-video w-full rounded-lg border-2 border-border-strong"
              referrerPolicy="no-referrer"
              src={`https://www.openstreetmap.org/export/embed.html?bbox=${coords.lng - 0.006},${coords.lat - 0.004},${coords.lng + 0.006},${coords.lat + 0.004}&layer=mapnik&marker=${coords.lat},${coords.lng}`}
            />
          ) : (
            <div className="dot-grid flex aspect-video items-center justify-center rounded-lg border-2 border-dashed text-sm text-muted-foreground">
              <MapPin className="mr-2 size-4" /> {t("studio.venue.noPin")}
            </div>
          )}
          {safeHttpUrl(mapUrl) && <img src={safeHttpUrl(mapUrl)!} alt={t("studio.venue.planPreview")} className="max-h-56 w-full rounded-lg border-2 border-border-strong object-contain" />}
        </div>
      </div>
    </Section>
  )
}

/* ------------------------------------------------------------------ tickets */

function TierEditor({ eventId, tier }: { eventId: string; tier: TicketTypeResponse }) {
  const { t } = useI18n()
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
      toast.success(t("studio.tiers.saved", { name: tier.name }))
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
          <span className="size-4 shrink-0 rounded-full border-2 border-ink" style={{ background: isHex(tier.color) ? tier.color : "transparent" }} aria-hidden />
          <span className="min-w-0 font-display text-xl leading-tight font-extrabold [overflow-wrap:anywhere]">{tier.name}</span>
          {tier.zone && <span className="font-mono text-[10px] tracking-widest text-muted-foreground uppercase">{tier.zone}</span>}
        </span>
        <span className="font-mono text-xs whitespace-nowrap tabular-nums sm:text-sm">
          {tier.price === 0 ? t("common.free") : formatMoney(tier.price, tier.currency)} · {t("studio.tiers.summary", { tickets: tier.quantity, perks: tier.perks.length })}
        </span>
      </summary>
      <div className="grid gap-4 border-t-2 border-dashed border-border p-4 sm:grid-cols-2 xl:grid-cols-4">
        <div className="space-y-1.5">
          <Label>{t("studio.currency.priceIn", { currency: tier.currency })}</Label>
          <Input type="number" min={0} step={currencyStep(tier.currency)} value={price} onChange={(e) => setPrice(e.target.value)} />
          <PriceWarning price={price} currency={tier.currency} />
        </div>
        <div className="space-y-1.5">
          <Label>{t("studio.tiers.usualPrice")}</Label>
          <Input type="number" min={0} step={currencyStep(tier.currency)} value={compareAt} onChange={(e) => setCompareAt(e.target.value)} placeholder="—" />
          <p className="text-xs text-muted-foreground">{t("studio.tiers.usualPriceHint")}</p>
        </div>
        <div className="space-y-1.5">
          <Label>{t("studio.tiers.zone")}</Label>
          <Input maxLength={60} value={zone} onChange={(e) => setZone(e.target.value)} placeholder={t("studio.tiers.zoneExample")} />
        </div>
        <div className="space-y-1.5">
          <Label>{t("studio.tiers.maxPerOrder")}</Label>
          <Input type="number" min={1} max={50} value={maxPerOrder} onChange={(e) => setMaxPerOrder(e.target.value)} />
        </div>
        <div className="space-y-1.5 sm:col-span-2 xl:col-span-3">
          <Label>{t("studio.tiers.included")}</Label>
          <Input maxLength={500} value={description} onChange={(e) => setDescription(e.target.value)} placeholder={t("studio.tiers.includedExample")} />
        </div>
        <div className="space-y-1.5">
          <Label>{t("studio.tiers.color")}</Label>
          <Input value={color} onChange={(e) => setColor(e.target.value)} placeholder="#ff5a36" className="font-mono" />
        </div>

        <div className="space-y-3 sm:col-span-2 xl:col-span-4">
          <p className="label-micro">{t("studio.tiers.perks")}</p>
          {perks.map((perk, i) => (
            <div key={i} className="grid gap-2 rounded-md border-2 border-border p-3 sm:grid-cols-[auto_1fr_1.4fr_1.2fr_auto]">
              <button
                type="button"
                onClick={() => updatePerk(i, { kind: perk.kind === "Gift" ? "Perk" : "Gift" })}
                className="flex h-10 items-center gap-1.5 rounded-md border-2 border-border-strong px-3 text-xs font-bold uppercase"
                aria-label={t("studio.tiers.kindSwitch", { kind: t(perk.kind === "Gift" ? "studio.tiers.gift" : "studio.tiers.perk") })}
              >
                {perk.kind === "Gift" ? <Gift className="size-4" /> : <Sparkles className="size-4" />} {t(perk.kind === "Gift" ? "studio.tiers.gift" : "studio.tiers.perk")}
              </button>
              <Input aria-label={t("studio.tiers.perkTitle")} maxLength={80} value={perk.title} onChange={(e) => updatePerk(i, { title: e.target.value })} placeholder={t("studio.tiers.perkTitleExample")} />
              <Input aria-label={t("studio.tiers.perkDetail")} maxLength={280} value={perk.detail ?? ""} onChange={(e) => updatePerk(i, { detail: e.target.value })} placeholder={t("studio.tiers.perkDetailExample")} />
              <Input aria-label={t("studio.tiers.perkImage")} value={perk.imageUrl ?? ""} onChange={(e) => updatePerk(i, { imageUrl: e.target.value })} placeholder={t("studio.tiers.perkImageExample")} />
              <Button type="button" variant="ghost" size="icon" aria-label={t("studio.tiers.removePerk")} onClick={() => setPerks((list) => list.filter((_, j) => j !== i))}>
                <Trash2 />
              </Button>
            </div>
          ))}
          <Button type="button" variant="outline" size="sm" disabled={perks.length >= 12} onClick={() => setPerks((list) => [...list, { kind: "Perk", title: "", detail: null, imageUrl: null }])}>
            <Plus /> {t("studio.tiers.addPerk")}
          </Button>
        </div>

        <div className="sm:col-span-2 xl:col-span-4">
          <Button variant="volt" disabled={save.isPending} onClick={() => save.mutate()}>
            <Save /> {save.isPending ? t("common.saving") : t("studio.tiers.save", { name: tier.name })}
          </Button>
        </div>
      </div>
    </details>
  )
}

/** Shown before the server refuses it: gateways don't charge tiny amounts, and a changed currency keeps the old numbers. */
function PriceWarning({ price, currency }: { price: string; currency: string }) {
  const { t } = useI18n()
  if (price === "" || isSellablePrice(Number(price), currency)) return null

  return (
    <p role="alert" className="text-xs font-medium text-destructive">
      {t("studio.currency.priceTooLow", { price: formatMoney(lowestPrice(currency), currency) })}
    </p>
  )
}

/** One currency for the whole event. It can change until the event goes on sale. */
function EventCurrency({ event }: { event: EventDetail }) {
  const { t } = useI18n()
  const change = useEventMutation(event.id, (code: string) => studioEventsApi.changeCurrency(event.id, code), t("studio.currency.changed"))
  const isDraft = event.status === "Draft"

  return (
    <div className="mb-5 max-w-xl space-y-1.5">
      <Label htmlFor="ev-currency">{t("studio.currency.label")}</Label>
      {isDraft ? (
        <select
          id="ev-currency"
          value={change.isPending ? change.variables : event.currency}
          disabled={change.isPending}
          onChange={(e) => change.mutate(e.target.value)}
          aria-describedby="ev-currency-hint"
          className="h-10 w-full rounded-md border-2 border-input bg-background px-3 text-sm"
        >
          {!CURRENCIES.some((c) => c.code === event.currency) && <option value={event.currency}>{event.currency}</option>}
          {CURRENCIES.map((c) => (
            <option key={c.code} value={c.code}>
              {currencyLabel(c.code)}
            </option>
          ))}
        </select>
      ) : (
        <p id="ev-currency" className="text-sm font-bold">
          {currencyLabel(event.currency)}
        </p>
      )}
      <p id="ev-currency-hint" className="text-xs text-muted-foreground">
        {t(!isDraft ? "studio.currency.locked" : event.ticketTypes.length > 0 ? "studio.currency.hintWithTiers" : "studio.currency.hint")}
      </p>
    </div>
  )
}

const POLICY_LABEL = {
  None: "refunds.policy.None",
  OnRequest: "refunds.policy.OnRequest",
  ThirtyDays: "refunds.policy.ThirtyDays",
  SevenDays: "refunds.policy.SevenDays",
  OneDay: "refunds.policy.OneDay"
} as const satisfies Record<RefundPolicy, TranslationKey>

/** Buyers see it before they pay. Once on sale it can only become more generous. */
function EventRefundPolicy({ event }: { event: EventDetail }) {
  const { t } = useI18n()
  const change = useEventMutation(event.id, (policy: string) => studioEventsApi.changeRefundPolicy(event.id, policy), t("refunds.policy.changed"))
  const editable = event.status === "Draft" || event.status === "Published"

  return (
    <div className="mb-5 max-w-xl space-y-1.5">
      <Label htmlFor="ev-refund-policy">{t("refunds.policy.label")}</Label>
      <select
        id="ev-refund-policy"
        value={change.isPending ? change.variables : event.refundPolicy}
        disabled={!editable || change.isPending}
        onChange={(e) => change.mutate(e.target.value)}
        aria-describedby="ev-refund-policy-hint"
        className="h-10 w-full rounded-md border-2 border-input bg-background px-3 text-sm"
      >
        {allowedPolicies(event.refundPolicy, event.status !== "Draft").map((policy) => (
          <option key={policy} value={policy}>
            {t(POLICY_LABEL[policy])}
          </option>
        ))}
      </select>
      <p id="ev-refund-policy-hint" className="text-xs text-muted-foreground">
        {t(event.status === "Draft" ? "refunds.policy.hint" : "refunds.policy.hintPublished")}
      </p>
    </div>
  )
}

export function TicketsSection({ event }: { event: EventDetail }) {
  const { t } = useI18n()
  const [name, setName] = useState("")
  const [price, setPrice] = useState("")
  const currency = event.currency
  const [quantity, setQuantity] = useState("")
  const plan = useSalesAllowance(event.organizationId, event.id, currency)
  const queryClient = useQueryClient()
  const create = useEventMutation(
    event.id,
    () => studioTiersApi.create({ eventId: event.id, name: name.trim(), price: Number(price), currency, quantity: Number(quantity) }),
    t("studio.tiers.added")
  )
  const overPlan = exceedsPlan(plan.data, Number(price), Number(quantity), currency)

  return (
    <Section title={t("studio.tiers.title")} description={t("studio.tiers.description")}>
      <EventCurrency event={event} />
      <EventRefundPolicy event={event} />
      <div className="space-y-3">
        {event.ticketTypes.map((tier) => (
          <TierEditor key={tier.ticketTypeId} eventId={event.id} tier={tier} />
        ))}
      </div>
      <form
        className="mt-5 grid gap-3 rounded-lg border-2 border-dashed border-border p-4 sm:grid-cols-[2fr_1fr_1fr_auto]"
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
        <Input aria-label={t("studio.tiers.name")} value={name} onChange={(e) => setName(e.target.value)} placeholder={t("studio.tiers.nameExample")} />
        <div className="space-y-1.5">
          <Input
            aria-label={t("studio.currency.priceIn", { currency })}
            type="number"
            min={0}
            step={currencyStep(currency)}
            value={price}
            onChange={(e) => setPrice(e.target.value)}
            placeholder={t("studio.currency.priceIn", { currency })}
          />
          <PriceWarning price={price} currency={currency} />
        </div>
        <Input aria-label={t("studio.tiers.quantity")} type="number" min={1} value={quantity} onChange={(e) => setQuantity(e.target.value)} placeholder={t("studio.tiers.howMany")} />
        <Button type="submit" disabled={create.isPending || !name.trim() || price === "" || !quantity || overPlan || !isSellablePrice(Number(price), currency)}>
          <Plus /> {t("studio.tiers.add")}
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
