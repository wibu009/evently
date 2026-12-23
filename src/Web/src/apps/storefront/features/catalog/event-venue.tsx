import { useState } from "react"
import { Map as MapIcon, MapPin, Navigation } from "lucide-react"

import type { EventDetail } from "@/shared/events"
import { useI18n } from "@/shared/i18n"
import { Button } from "@/shared/ui/button"

function isValidCoord(lat: number | null, lng: number | null): lat is number {
  return lat !== null && lng !== null && Number.isFinite(lat) && Number.isFinite(lng) && Math.abs(lat) <= 90 && Math.abs(lng) <= 180
}

/** Directions in the visitor's favourite app; coordinates when the organizer pinned the venue, address otherwise. */
function directionLinks(event: EventDetail) {
  const hasPin = isValidCoord(event.latitude, event.longitude)
  const destination = hasPin ? `${event.latitude},${event.longitude}` : encodeURIComponent(event.location)

  return [
    { label: "Google Maps", href: `https://www.google.com/maps/dir/?api=1&destination=${destination}` },
    { label: "Apple Maps", href: `https://maps.apple.com/?daddr=${destination}` },
    { label: "Waze", href: hasPin ? `https://waze.com/ul?ll=${destination}&navigate=yes` : `https://waze.com/ul?q=${destination}&navigate=yes` }
  ]
}

function osmEmbed(lat: number, lng: number): string {
  const d = 0.006
  const bbox = [lng - d, lat - d * 0.6, lng + d, lat + d * 0.6].map((n) => n.toFixed(5)).join(",")
  return `https://www.openstreetmap.org/export/embed.html?bbox=${bbox}&layer=mapnik&marker=${lat.toFixed(5)},${lng.toFixed(5)}`
}

/**
 * Where it is and how to get there: an OpenStreetMap pin (no API key, no tracking until the
 * visitor opts in) and one-tap directions.
 */
export function VenueSection({ event }: { event: EventDetail }) {
  const { t } = useI18n()
  const [mapOn, setMapOn] = useState(false)
  const hasPin = isValidCoord(event.latitude, event.longitude)

  return (
    <section aria-labelledby="venue-title" className="grid gap-6 lg:grid-cols-[minmax(0,1fr)_minmax(0,1.3fr)]">
      <div>
        <p className="label-micro">{t("eventDetail.venue")}</p>
        <h2 id="venue-title" className="mt-2 font-display text-4xl font-extrabold tracking-tight">
          {event.venueName ?? event.location.split(",")[0]}
        </h2>
        <p className="mt-2 flex items-start gap-2 text-muted-foreground">
          <MapPin className="mt-0.5 size-4 shrink-0" /> {event.location}
        </p>
        <div className="mt-5 flex flex-wrap gap-2">
          {directionLinks(event).map((link) => (
            <Button key={link.label} asChild variant="outline" size="sm">
              <a href={link.href} target="_blank" rel="noreferrer noopener">
                <Navigation /> {link.label}
              </a>
            </Button>
          ))}
        </div>
      </div>

      <div className="relative aspect-[16/10] overflow-hidden rounded-lg border-2 border-border-strong bg-muted">
        {hasPin && mapOn ? (
          <iframe
            title={t("eventDetail.mapTitle", { name: event.venueName ?? event.location })}
            sandbox="allow-scripts allow-same-origin"
            src={osmEmbed(event.latitude!, event.longitude!)}
            className="h-full w-full"
            loading="lazy"
            referrerPolicy="no-referrer"
          />
        ) : (
          <div className="dot-grid flex h-full flex-col items-center justify-center gap-3 p-6 text-center">
            <MapIcon className="size-8 text-muted-foreground" />
            {hasPin ? (
              <Button variant="volt" onClick={() => setMapOn(true)}>
                {t("eventDetail.showMap")}
              </Button>
            ) : (
              <p className="max-w-xs text-sm text-muted-foreground">{t("eventDetail.noPinYet")}</p>
            )}
            {hasPin && <p className="font-mono text-[10px] tracking-wider text-muted-foreground uppercase">{t("eventDetail.osmAttribution")}</p>}
          </div>
        )}
      </div>
    </section>
  )
}
