import type {
  CategoryResponse,
  ContentBlock,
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
import { api } from "@/shared/lib/http"
import type {
  AuditEntry,
  CheckInResult,
  EventStatistics,
  GatewayCredentialsBody,
  ManagedEventRow,
  MyOrganization,
  Organization,
  OrganizationFeeAccountOverview,
  OrderRefunds,
  OrdersPage,
  OrgRole,
  PaymentConnection,
  PaymentProviderOptions,
  PromoCodesPage,
  PublishAttestationPolicy,
  RefundTask,
  RevenueSummary,
  SalesAllowance,
  SellerAgreementText,
  SellerDetails,
  SellerEntityType,
  SellerProfile,
  SellerStatement
} from "./types"

/** Taking owner rights away waits: `effectiveAtUtc` is when it happens, null when it already did. */
interface MemberChange {
  effectiveAtUtc: string | null
}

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
  updateAppearance: (id: string, body: OrganizationAppearanceBody) => api.put<void>(`/organizations/${id}/appearance`, body),
  invite: (id: string, body: { email: string; role: OrgRole }) => api.post<{ memberId: string }>(`/organizations/${id}/members`, body),
  changeRole: (id: string, memberId: string, role: OrgRole) => api.put<MemberChange>(`/organizations/${id}/members/${memberId}`, { role }),
  removeMember: (id: string, memberId: string) => api.delete<MemberChange>(`/organizations/${id}/members/${memberId}`),
  cancelOwnerExit: (id: string, memberId: string) => api.delete<void>(`/organizations/${id}/members/${memberId}/owner-exit`),
  events: (id: string, signal?: AbortSignal) => api.get<ManagedEventRow[]>(`/organizations/${id}/events`, signal),
  auditLog: (id: string, signal?: AbortSignal) => api.get<AuditEntry[]>(`/organizations/${id}/audit-log`, signal),
  orgAuditLog: (id: string, signal?: AbortSignal) => api.get<AuditEntry[]>(`/organizations/${id}/org-audit-log`, signal),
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

export const salesPlanApi = {
  allowance: (organizationId: string, query: { eventId?: string; currency?: string }, signal?: AbortSignal) => {
    const params = new URLSearchParams()
    if (query.eventId) params.set("eventId", query.eventId)
    if (query.currency) params.set("currency", query.currency)
    const suffix = params.size > 0 ? `?${params.toString()}` : ""
    return api.get<SalesAllowance>(`/organizations/${organizationId}/sales-allowance${suffix}`, signal)
  },
  requestVerification: (organizationId: string, note: string | null) =>
    api.post<void>(`/organizations/${organizationId}/verification-request`, { note })
}

export interface AppearanceBody {
  layout: PageLayout
  typeface: PageTypeface
  texture: PageTexture
  surfaceStyle: PageSurfaceStyle
  cornerStyle: PageCornerStyle
  ornamentStyle: PageOrnamentStyle
  headlineStyle: PageHeadlineStyle
  accentColor: string | null
  backgroundColor: string | null
  foregroundColor: string | null
  darkAccentColor: string | null
  darkBackgroundColor: string | null
  darkForegroundColor: string | null
  tagline: string | null
  heroBannerUrl: string | null
}

export interface OrganizationAppearanceBody extends AppearanceBody {
  eventListStyle: OrganizationEventListStyle
  logoUrl: string | null
  websiteUrl: string | null
  location: string | null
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
  /** Drafts only. The tiers follow, and their prices keep their numbers. */
  changeCurrency: (eventId: string, currency: string) => api.put<void>(`/events/${eventId}/currency`, { currency }),
  changeRefundPolicy: (eventId: string, refundPolicy: string) => api.put<void>(`/events/${eventId}/refund-policy`, { refundPolicy }),
  updateAppearance: (eventId: string, body: AppearanceBody) => api.put<void>(`/events/${eventId}/appearance`, body),
  /** Replaces all sections; the array order is the page order. */
  updateContentBlocks: (eventId: string, blocks: ContentBlock[]) => api.put<void>(`/events/${eventId}/content-blocks`, { blocks }),
  updateVenue: (eventId: string, body: { venueName: string | null; latitude: number | null; longitude: number | null; venueMapUrl: string | null }) =>
    api.put<void>(`/events/${eventId}/venue`, body),
  addMedia: (eventId: string, body: { imageUrl: string; setAsCover: boolean; kind?: string | null; caption?: string | null }) =>
    api.post<{ id: string }>(`/events/${eventId}/images`, body),
  removeMedia: (eventId: string, imageId: string) => api.delete<void>(`/events/${eventId}/images/${imageId}`),
  setCover: (eventId: string, imageId: string) => api.put<void>(`/events/${eventId}/images/${imageId}/cover`),
  publishAttestation: (signal?: AbortSignal) => api.get<PublishAttestationPolicy>("/events/publish-attestation", signal),
  publish: (eventId: string, body?: { attestationVersion: string; attestationHash: string; permitReference?: string | null }) =>
    api.put<void>(`/events/${eventId}/publish`, body),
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
  revealBuyerEmail: (organizationId: string, orderId: string) =>
    api.ticketing.post<{ email: string }>(`/organizations/${organizationId}/orders/${orderId}/buyer-email`, {}),
  statement: (organizationId: string, year: number, signal?: AbortSignal) =>
    api.ticketing.get<SellerStatement>(`/organizations/${organizationId}/statements?year=${year}`, signal),
  /** Every sale and refund line of the year (or one month) as CSV. */
  downloadLedger: (organizationId: string, year: number, month?: number) =>
    api.ticketing.download(
      `/organizations/${organizationId}/ledger.csv?year=${year}${month ? `&month=${month}` : ""}`,
      `evently-ledger-${year}${month ? `-${String(month).padStart(2, "0")}` : ""}.csv`
    )
}

/** Reading needs access to the sales; everything that moves money asks for a fresh second factor (step-up). */
export const refundsApi = {
  tasks: (organizationId: string, signal?: AbortSignal) => api.ticketing.get<RefundTask[]>(`/organizations/${organizationId}/refund-requests`, signal),
  order: (organizationId: string, orderId: string, signal?: AbortSignal) =>
    api.ticketing.get<OrderRefunds>(`/organizations/${organizationId}/orders/${orderId}/refunds`, signal),
  /** Voids these tickets and returns what was paid for them. */
  tickets: (organizationId: string, orderId: string, ticketIds: string[], reason?: string) =>
    api.ticketing.post<void>(`/organizations/${organizationId}/orders/${orderId}/refunds`, { ticketIds, reason: reason ?? null }),
  /** Money only: the buyer keeps the tickets until everything is refunded. */
  amount: (paymentId: string, amount: number) => api.payments.put<void>(`/payments/${paymentId}/refund`, { amount }),
  approve: (organizationId: string, refundId: string) =>
    api.ticketing.put<void>(`/organizations/${organizationId}/refund-requests/${refundId}/approve`, { note: null }),
  decline: (organizationId: string, refundId: string, note: string) =>
    api.ticketing.put<void>(`/organizations/${organizationId}/refund-requests/${refundId}/decline`, { note }),
  /** "I have paid the buyer myself", for gateways that cannot refund. */
  settle: (paymentId: string, refundId: string) => api.payments.put<void>(`/payments/${paymentId}/refunds/${refundId}/settle`)
}

export const paymentConnectionsApi = {
  options: (organizationId: string, signal?: AbortSignal) =>
    api.payments.get<PaymentProviderOptions>(`/organizations/${organizationId}/payment-connections/options`, signal),
  /** Returns Stripe's onboarding link; the seller comes back to /payments?stripe=return&connection=… */
  startStripeConnect: (organizationId: string) =>
    api.payments.post<{ connectionId: string; onboardingUrl: string }>(`/organizations/${organizationId}/payment-connections/stripe-connect`),
  refreshStripeConnect: (organizationId: string, connectionId: string) =>
    api.payments.post<PaymentConnection>(`/organizations/${organizationId}/payment-connections/${connectionId}/stripe-connect/refresh`),
  list: (organizationId: string, signal?: AbortSignal) =>
    api.payments.get<PaymentConnection[]>(`/organizations/${organizationId}/payment-connections`, signal),
  create: (
    organizationId: string,
    body: {
      provider: number
      mode: number
      displayLabel: string
      supportedCurrencies: string[]
      credentials: GatewayCredentialsBody
    }
  ) => api.payments.post<PaymentConnection>(`/organizations/${organizationId}/payment-connections`, body),
  rotate: (organizationId: string, connectionId: string, credentials: GatewayCredentialsBody) =>
    api.payments.post<PaymentConnection>(`/organizations/${organizationId}/payment-connections/${connectionId}/rotate`, { credentials }),
  verify: (organizationId: string, connectionId: string) =>
    api.payments.post<PaymentConnection>(`/organizations/${organizationId}/payment-connections/${connectionId}/verify`),
  disable: (organizationId: string, connectionId: string) =>
    api.payments.delete<void>(`/organizations/${organizationId}/payment-connections/${connectionId}`)
}

export const feeAccountApi = {
  overview: (organizationId: string, signal?: AbortSignal) =>
    api.ticketing.get<OrganizationFeeAccountOverview>(`/organizations/${organizationId}/fee-account`, signal)
}

