import type { CategoryResponse, EventDetail, PageLayout, PageTexture, PageTypeface } from "@/features/catalog"
import { api } from "@/shared/lib/http"
import type {
  AuditEntry,
  CheckInResult,
  EventStatistics,
  ManagedEventRow,
  MyOrganization,
  Organization,
  OrdersPage,
  OrgRole,
  PromoCodesPage,
  RevenueSummary,
  SellerAgreementText,
  SellerDetails,
  SellerEntityType,
  SellerProfile,
  SellerStatement
} from "./types"

/**
 * Studio endpoints. Every call carries a Studio token (MFA) and is checked server-side against the
 * caller's role in the organization that owns the target; a foreign id answers 404.
 */
export const organizationsApi = {
  /** Also activates invitations sent to my verified email. */
  mine: (signal?: AbortSignal) => api.get<MyOrganization[]>("/organizations/mine", signal),
  get: (id: string, signal?: AbortSignal) => api.get<Organization>(`/organizations/${id}`, signal),
  create: (body: { name: string; slug: string }) => api.post<{ id: string }>("/organizations", body),
  update: (id: string, body: { name: string; description: string | null }) => api.put<void>(`/organizations/${id}`, body),
  invite: (id: string, body: { email: string; role: OrgRole }) => api.post<{ memberId: string }>(`/organizations/${id}/members`, body),
  changeRole: (id: string, memberId: string, role: OrgRole) => api.put<void>(`/organizations/${id}/members/${memberId}`, { role }),
  removeMember: (id: string, memberId: string) => api.delete<void>(`/organizations/${id}/members/${memberId}`),
  events: (id: string, signal?: AbortSignal) => api.get<ManagedEventRow[]>(`/organizations/${id}/events`, signal),
  auditLog: (id: string, signal?: AbortSignal) => api.get<AuditEntry[]>(`/organizations/${id}/audit-log`, signal),
  salesAuditLog: (id: string, signal?: AbortSignal) => api.ticketing.get<AuditEntry[]>(`/organizations/${id}/sales-audit-log`, signal),
  seller: (id: string, signal?: AbortSignal) => api.get<SellerProfile>(`/organizations/${id}/seller`, signal),
  // The API binds the entity type as its enum number: 0 = individual, 1 = business.
  updateSeller: (id: string, body: Omit<SellerDetails, "entityType" | "timeZone"> & { entityType: SellerEntityType; timeZone: string | null }) =>
    api.put<void>(`/organizations/${id}/seller`, { ...body, entityType: body.entityType === "Business" ? 1 : 0 }),
  sellerAgreement: (signal?: AbortSignal) => api.get<SellerAgreementText>("/seller-agreement", signal),
  // The acceptance quotes the exact text shown (version + SHA-256); the server refuses anything but the current text.
  acceptSellerAgreement: (id: string, version: string, textSha256: string) =>
    api.post<void>(`/organizations/${id}/seller/agreement`, { version, textSha256 })
}

export interface AppearanceBody {
  layout: PageLayout
  typeface: PageTypeface
  texture: PageTexture
  accentColor: string | null
  backgroundColor: string | null
  foregroundColor: string | null
  tagline: string | null
  heroBannerUrl: string | null
}

export interface PerkBody {
  kind: "Perk" | "Gift"
  title: string
  detail: string | null
  imageUrl: string | null
}

export const studioEventsApi = {
  /** Drafts included; only for members of the owning organization. */
  get: (eventId: string, signal?: AbortSignal) => api.get<EventDetail>(`/events/${eventId}/manage`, signal),
  create: (body: {
    organizationId: string
    categoryId: string
    title: string
    description: string
    location: string
    startAtUtc: string
    endAtUtc?: string | null
  }) => api.post<string>("/events", body),
  update: (eventId: string, body: { title: string; description: string; location: string }) => api.put<void>(`/events/${eventId}`, body),
  updateAppearance: (eventId: string, body: AppearanceBody) => api.put<void>(`/events/${eventId}/appearance`, body),
  updateVenue: (eventId: string, body: { venueName: string | null; latitude: number | null; longitude: number | null; venueMapUrl: string | null }) =>
    api.put<void>(`/events/${eventId}/venue`, body),
  addMedia: (eventId: string, body: { imageUrl: string; setAsCover: boolean; kind?: string | null; caption?: string | null }) =>
    api.post<{ id: string }>(`/events/${eventId}/images`, body),
  removeMedia: (eventId: string, imageId: string) => api.delete<void>(`/events/${eventId}/images/${imageId}`),
  setCover: (eventId: string, imageId: string) => api.put<void>(`/events/${eventId}/images/${imageId}/cover`),
  publish: (eventId: string) => api.put<void>(`/events/${eventId}/publish`),
  complete: (eventId: string) => api.put<void>(`/events/${eventId}/complete`),
  reschedule: (eventId: string, body: { startAtUtc: string; endAtUtc?: string | null }) => api.put<void>(`/events/${eventId}/reschedule`, body),
  cancel: (eventId: string) => api.delete<void>(`/events/${eventId}/cancel`),
  statistics: (eventId: string, signal?: AbortSignal) => api.get<EventStatistics>(`/event-statistics/${eventId}`, signal)
}

export const studioTiersApi = {
  create: (body: { eventId: string; name: string; price: number; currency: string; quantity: number }) => api.post<string>("/ticket-types", body),
  updatePrice: (ticketTypeId: string, price: number) => api.put<void>(`/ticket-types/${ticketTypeId}/price`, { price }),
  updateDesign: (ticketTypeId: string, body: { color: string | null; backgroundImageUrl: string | null }) =>
    api.put<void>(`/ticket-types/${ticketTypeId}/design`, body),
  updateDetails: (
    ticketTypeId: string,
    body: { description: string | null; zone: string | null; compareAtPrice: number | null; maxPerOrder: number; perks: PerkBody[] }
  ) => api.put<void>(`/ticket-types/${ticketTypeId}/details`, body)
}

export const categoriesApi = {
  list: (signal?: AbortSignal) => api.get<CategoryResponse[]>("/categories", signal)
}

export const doorApi = {
  /** Bound to the door's event: a ticket for another show answers "WrongEvent". */
  checkInByCode: (ticketCode: string, eventId: string) => api.put<CheckInResult>("/attendees/check-in-by-code", { ticketCode, eventId })
}

export const promoCodesApi = {
  list: (organizationId: string, page = 1, pageSize = 50, signal?: AbortSignal) =>
    api.ticketing.get<PromoCodesPage>(`/organizations/${organizationId}/promo-codes?page=${page}&pageSize=${pageSize}`, signal),
  create: (
    organizationId: string,
    body: {
      code: string
      discountType: number
      discountValue: number
      currency: string
      maxRedemptions?: number | null
      validFromUtc?: string | null
      validUntilUtc?: string | null
    }
  ) => api.ticketing.post<string>(`/organizations/${organizationId}/promo-codes`, body),
  deactivate: (promoCodeId: string) => api.ticketing.put<void>(`/promo-codes/${promoCodeId}/deactivate`)
}

export const salesApi = {
  revenue: (organizationId: string, year: number, signal?: AbortSignal) =>
    api.ticketing.get<RevenueSummary>(`/organizations/${organizationId}/revenue?year=${year}`, signal),
  orders: (organizationId: string, params: { eventId?: string; cursor?: string | null }, signal?: AbortSignal) => {
    const query = new URLSearchParams({ limit: "25" })
    if (params.eventId) query.set("eventId", params.eventId)
    if (params.cursor) query.set("cursor", params.cursor)
    return api.ticketing.get<OrdersPage>(`/organizations/${organizationId}/orders?${query.toString()}`, signal)
  },
  /** Finance action; the API asks for a fresh second factor (step-up). */
  refund: (paymentId: string, amount?: number) => api.ticketing.put<void>(`/payments/${paymentId}/refund`, { amount: amount ?? null }),
  statement: (organizationId: string, year: number, signal?: AbortSignal) =>
    api.ticketing.get<SellerStatement>(`/organizations/${organizationId}/statements?year=${year}`, signal),
  /** Every sale and refund line of the year (or one month) as CSV. */
  downloadLedger: (organizationId: string, year: number, month?: number) =>
    api.ticketing.download(
      `/organizations/${organizationId}/ledger.csv?year=${year}${month ? `&month=${month}` : ""}`,
      `evently-ledger-${year}${month ? `-${String(month).padStart(2, "0")}` : ""}.csv`
    )
}
