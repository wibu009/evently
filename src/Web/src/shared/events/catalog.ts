import { format, isThisWeek, isToday, isTomorrow } from "date-fns"

import { getActiveLocaleMeta, translate } from "@/shared/i18n"
import type { EventSummary } from "./types"
/**
 * Poster palettes for events that have no artwork. Deterministic per event so a
 * card looks the same everywhere it appears (catalog, landing, cart, tickets).
 */
export interface PosterPalette {
  bg: string
  fg: string
  accent: string
  pattern: "rings" | "stripes" | "grid" | "sun" | "waves" | "dots"
}

const palettes: PosterPalette[] = [
  { bg: "#d7ff3c", fg: "#121210", accent: "#ff5a36", pattern: "rings" },
  { bg: "#ff5a36", fg: "#121210", accent: "#fff3d6", pattern: "stripes" },
  { bg: "#1c1c1a", fg: "#f4efe4", accent: "#d7ff3c", pattern: "grid" },
  { bg: "#7aa7ff", fg: "#121210", accent: "#fff3d6", pattern: "sun" },
  { bg: "#f4efe4", fg: "#121210", accent: "#ff5a36", pattern: "waves" },
  { bg: "#ff8fd1", fg: "#121210", accent: "#121210", pattern: "dots" },
  { bg: "#2b2f6b", fg: "#f4efe4", accent: "#ff8fd1", pattern: "rings" },
  { bg: "#ffb321", fg: "#121210", accent: "#2b2f6b", pattern: "sun" }
]

export function hashString(value: string): number {
  let hash = 2166136261
  for (let i = 0; i < value.length; i++) {
    hash ^= value.charCodeAt(i)
    hash = Math.imul(hash, 16777619)
  }
  return hash >>> 0
}

export function paletteFor(seed: string): PosterPalette {
  return palettes[hashString(seed) % palettes.length]
}

export function cityOf(location: string): string {
  const parts = location.split(",").map((p) => p.trim()).filter(Boolean)
  return parts.length > 1 ? parts[parts.length - 1] : (parts[0] ?? translate("time.tba"))
}

export function venueOf(location: string): string {
  return location.split(",")[0]?.trim() || location
}

export function dateParts(utc: string) {
  const date = new Date(utc)
  const locale = getActiveLocaleMeta().dateFnsLocale
  return {
    day: format(date, "dd", { locale }),
    month: format(date, "MMM", { locale }).toUpperCase(),
    weekday: format(date, "EEE", { locale }).toUpperCase(),
    time: format(date, "HH:mm", { locale }),
    year: format(date, "yyyy", { locale })
  }
}

/** "Tonight", "Tomorrow", "This Fri" or "12 Dec" — the way a poster would say it. */
export function whenLabel(utc: string): string {
  const date = new Date(utc)
  const locale = getActiveLocaleMeta().dateFnsLocale
  if (isToday(date)) return translate("time.tonight")
  if (isTomorrow(date)) return translate("time.tomorrow")
  if (isThisWeek(date, { weekStartsOn: 1 })) return translate("time.thisDay", { day: format(date, "EEE", { locale }) })
  return format(date, "d MMM", { locale })
}

export function isUpcoming(event: Pick<EventSummary, "startAtUtc" | "endAtUtc">, now = Date.now()): boolean {
  const end = event.endAtUtc ? new Date(event.endAtUtc).getTime() : new Date(event.startAtUtc).getTime()
  return end >= now
}

/** Window presets for the catalog's "when" filter, as ISO bounds. */
export type WhenFilter = "upcoming" | "week" | "month" | "all"

export function getWhenFilters(): { value: WhenFilter; label: string }[] {
  return [
    { value: "upcoming", label: translate("time.upcoming") },
    { value: "week", label: translate("time.next7Days") },
    { value: "month", label: translate("time.next30Days") },
    { value: "all", label: translate("time.anyTime") }
  ]
}

export const whenFilters: { value: WhenFilter; label: string }[] = [
  { value: "upcoming", label: "Upcoming" },
  { value: "week", label: "Next 7 days" },
  { value: "month", label: "Next 30 days" },
  { value: "all", label: "Any time" }
]

export function parseWhen(value: string | null): WhenFilter {
  return value === "week" || value === "month" || value === "all" ? value : "upcoming"
}

export function whenRange(filter: WhenFilter, now = new Date()): { startDate?: string; endDate?: string } {
  const start = new Date(now)
  start.setMinutes(0, 0, 0)

  switch (filter) {
    case "upcoming":
      return { startDate: start.toISOString() }
    case "week": {
      const end = new Date(start)
      end.setDate(end.getDate() + 7)
      return { startDate: start.toISOString(), endDate: end.toISOString() }
    }
    case "month": {
      const end = new Date(start)
      end.setDate(end.getDate() + 31)
      return { startDate: start.toISOString(), endDate: end.toISOString() }
    }
    default:
      return {}
  }
}
