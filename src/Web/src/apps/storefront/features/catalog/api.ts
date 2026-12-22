import { api } from "@/shared/lib/http"
import type {
  BrowsePage,
  CategoryResponse,
  DiscoveryResponse,
  EventAvailability,
  EventDetail,
  OrganizerProfile,
  TicketTypeResponse
} from "@/shared/events"

/**
 * Public, read-only catalog endpoints. Anything that changes the catalog lives in Studio
 * (src/studio) so it never ships in the storefront bundle.
 */
export interface BrowseParams {
  search?: string
  categoryId?: string
  organizer?: string
  from?: string
  to?: string
  deals?: boolean
  sort?: "soonest" | "newest"
  cursor?: string | null
  limit?: number
}

export function browseQueryString(params: BrowseParams): string {
  const query = new URLSearchParams()
  if (params.search) query.set("search", params.search)
  if (params.categoryId) query.set("categoryId", params.categoryId)
  if (params.organizer) query.set("organizer", params.organizer)
  if (params.from) query.set("from", params.from)
  if (params.to) query.set("to", params.to)
  if (params.deals) query.set("deals", "true")
  if (params.sort) query.set("sort", params.sort)
  if (params.cursor) query.set("cursor", params.cursor)
  query.set("limit", String(params.limit ?? 24))

  return query.toString()
}

export const eventsApi = {
  /** Curated rails; the server caches them for a minute. */
  discover: (signal?: AbortSignal) =>
    api.get<DiscoveryResponse>(`/discover?tzOffset=${-new Date().getTimezoneOffset()}`, signal),
  /** Keyset-paginated search: pass `nextCursor` back for the next page. */
  browse: (params: BrowseParams, signal?: AbortSignal) => api.get<BrowsePage>(`/events/browse?${browseQueryString(params)}`, signal),
  get: (eventId: string, signal?: AbortSignal) => api.get<EventDetail>(`/events/${eventId}`, signal),
  /** Live stock per tier, straight from the inventory checkout locks. */
  availability: (eventId: string, signal?: AbortSignal) =>
    api.ticketing.get<EventAvailability>(`/events/${eventId}/availability`, signal),
  organizer: (slug: string, signal?: AbortSignal) => api.get<OrganizerProfile>(`/organizers/${encodeURIComponent(slug)}`, signal),
  report: (
    eventId: string,
    body: { category: number; details: string; evidenceUrl?: string | null; reporterEmail?: string | null }
  ) => api.post<{ id: string; referenceNumber: string }>(`/events/${eventId}/reports`, body)
}

export const ticketTypesApi = {
  get: (ticketTypeId: string, signal?: AbortSignal) =>
    api.get<TicketTypeResponse & { eventId: string }>(`/ticket-types/${ticketTypeId}`, signal)
}

export const categoriesApi = {
  list: (signal?: AbortSignal) => api.get<CategoryResponse[]>("/categories", signal)
}
