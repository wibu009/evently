import { useQueries, useQuery } from "@tanstack/react-query"

import { eventsApi, ticketTypesApi } from "./api"
import type { EventDetail } from "@/shared/events"
import { translate } from "@/shared/i18n"

const LOOKUP_STALE_MS = 5 * 60_000

export const eventQueryOptions = (eventId: string) => ({
  queryKey: ["event", eventId] as const,
  queryFn: ({ signal }: { signal: AbortSignal }) => eventsApi.get(eventId, signal),
  staleTime: LOOKUP_STALE_MS,
  enabled: eventId.length > 0
})

export interface TicketTypeInfo {
  ticketTypeId: string
  name: string
  eventId: string | null
  event: EventDetail | null
}

/**
 * Ticketing only knows ticket-type IDs (carts, orders, tickets). This resolves
 * them to human names through the public Events API, cached per id, so every
 * page shows "VIP Terrace · Summer Sound Festival" instead of a GUID.
 */
export function useTicketTypeInfo(ticketTypeIds: string[], knownEventIds: Record<string, string> = {}) {
  const unique = [...new Set(ticketTypeIds)]

  const typeQueries = useQueries({
    queries: unique.map((id) => ({
      queryKey: ["ticket-type", id] as const,
      queryFn: ({ signal }: { signal: AbortSignal }) => ticketTypesApi.get(id, signal),
      staleTime: LOOKUP_STALE_MS,
      enabled: !knownEventIds[id]
    }))
  })

  const eventIdByType = new Map<string, string>()
  unique.forEach((id, i) => {
    const eventId = knownEventIds[id] ?? typeQueries[i]?.data?.eventId
    if (eventId) eventIdByType.set(id, eventId)
  })

  const eventIds = [...new Set(eventIdByType.values())]
  const eventQueries = useQueries({
    queries: eventIds.map((eventId) => eventQueryOptions(eventId))
  })

  const events = new Map<string, EventDetail>()
  eventQueries.forEach((q) => {
    if (q.data) events.set(q.data.id, q.data)
  })

  const lookup = (ticketTypeId: string): TicketTypeInfo => {
    const eventId = eventIdByType.get(ticketTypeId) ?? null
    const event = eventId ? (events.get(eventId) ?? null) : null
    const fromEvent = event?.ticketTypes.find((t) => t.ticketTypeId === ticketTypeId)
    const fromQuery = typeQueries[unique.indexOf(ticketTypeId)]?.data

    return {
      ticketTypeId,
      name: fromEvent?.name ?? fromQuery?.name ?? translate("pass.ticket"),
      eventId,
      event
    }
  }

  const isLoading = typeQueries.some((q) => q.isPending && q.fetchStatus !== "idle") || eventQueries.some((q) => q.isPending)

  return { lookup, isLoading }
}

export function useEvent(eventId: string | null | undefined) {
  return useQuery({ ...eventQueryOptions(eventId ?? ""), enabled: Boolean(eventId) })
}
