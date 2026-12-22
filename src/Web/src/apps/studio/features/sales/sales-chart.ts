import type { CurrencyRevenue } from "../../shared/types"

export const WINDOW_DAYS = 30

/** The 30 calendar days ending on the latest sale, with quiet days as zero (not just the days that had sales). */
export function lastThirtyDays(days: CurrencyRevenue["days"]): CurrencyRevenue["days"] {
  const byDate = new Map(days.map((d) => [d.date, d]))
  const end = new Date(`${days[days.length - 1].date}T00:00:00Z`)

  return Array.from({ length: WINDOW_DAYS }, (_, i) => {
    const day = new Date(end)
    day.setUTCDate(end.getUTCDate() - (WINDOW_DAYS - 1 - i))
    const date = day.toISOString().slice(0, 10)
    return byDate.get(date) ?? { date, gross: 0, net: 0, ticketsSold: 0 }
  })
}
