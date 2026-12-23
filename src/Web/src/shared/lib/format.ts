import { format, formatDistanceToNowStrict } from "date-fns"

import { getActiveLocaleMeta } from "@/shared/i18n"

/** "symbol" and not "narrowSymbol": a Canadian and a US price must not both read "$28". */
export function formatMoney(amount: number, currency: string, localeOverride?: string): string {
  const locale = localeOverride ?? getActiveLocaleMeta().intlLocale
  return new Intl.NumberFormat(locale, {
    style: "currency",
    currency: currency || "USD",
    currencyDisplay: "symbol"
  }).format(amount)
}

export function formatEventDate(startAtUtc: string, endAtUtc?: string | null): string {
  const start = new Date(startAtUtc)
  const locale = getActiveLocaleMeta().dateFnsLocale

  if (!endAtUtc) {
    return format(start, "EEE, d MMM yyyy · HH:mm", { locale })
  }

  const end = new Date(endAtUtc)

  if (start.toDateString() === end.toDateString()) {
    return `${format(start, "EEE, d MMM yyyy · HH:mm", { locale })} — ${format(end, "HH:mm", { locale })}`
  }

  return `${format(start, "d MMM yyyy HH:mm", { locale })} — ${format(end, "d MMM yyyy HH:mm", { locale })}`
}

export function formatDay(utc: string): string {
  return format(new Date(utc), "d MMM yyyy", { locale: getActiveLocaleMeta().dateFnsLocale })
}

/** 0.0044 → "0.44%" ("0,44%" in Vietnamese). */
export function formatPercent(ratio: number): string {
  return new Intl.NumberFormat(getActiveLocaleMeta().intlLocale, { style: "percent", minimumFractionDigits: 2, maximumFractionDigits: 2 }).format(ratio)
}

/** "March" or "March 2026" in the chosen language, never the browser's; month counts from 1. */
export function formatMonth(month: number, year?: number): string {
  const name = new Intl.DateTimeFormat(getActiveLocaleMeta().intlLocale, {
    month: "long",
    year: year === undefined ? undefined : "numeric",
    timeZone: "UTC"
  }).format(new Date(Date.UTC(year ?? 2000, month - 1, 1)))
  return name.charAt(0).toUpperCase() + name.slice(1)
}

export function formatRelative(utc: string): string {
  return formatDistanceToNowStrict(new Date(utc), { addSuffix: true, locale: getActiveLocaleMeta().dateFnsLocale })
}

export function formatDateTime(utc: string): string {
  return format(new Date(utc), "d MMM yyyy · HH:mm", { locale: getActiveLocaleMeta().dateFnsLocale })
}

/** A UTC instant as wall-clock time in a legal entity's own zone (statements and receipts are cut there). */
export function formatDateTimeInZone(utc: string, timeZone: string): string {
  try {
    const intl = getActiveLocaleMeta().code === "en" ? "en-GB" : getActiveLocaleMeta().intlLocale
    return new Intl.DateTimeFormat(intl, { dateStyle: "medium", timeStyle: "short", timeZone }).format(new Date(utc))
  } catch {
    return formatDateTime(utc)
  }
}

export function formatDateTimeInput(utc: string): string {
  return format(new Date(utc), "yyyy-MM-dd'T'HH:mm")
}

export function normalizeDateTimeInput(value: string): string {
  return new Date(value).toISOString()
}
