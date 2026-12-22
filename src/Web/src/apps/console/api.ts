import type { CategoryResponse } from "@/shared/events"
import { api } from "@/shared/lib/http"

export type OrgStatus = "Unverified" | "Verified" | "Suspended"

export interface PlatformOrganization {
  id: string
  name: string
  slug: string
  status: OrgStatus
  statusReason: string | null
  createdAtUtc: string
  members: number
  events: number
  liveEvents: number
  /** Set while the owner's verification request waits for staff. */
  verificationRequestedAtUtc: string | null
  verificationRequestNote: string | null
}

export interface PlatformRevenueRow {
  organizationId: string
  currency: string
  gross: number
  fees: number
  ticketsSold: number
  orders: number
}

export interface LegalParty {
  legalName: string
  tradingName: string | null
  countryCode: string
  taxId: string | null
  address: string
  email: string
  entityType: "Individual" | "Business"
  vatRegistered: boolean
}

export interface FeeStatementLine {
  organizationId: string
  seller: LegalParty | null
  currency: string
  tickets: number
  gross: number
  fees: number
  feeRefunds: number
  netFees: number
  orders: number
}

export interface FeeStatement {
  year: number
  month: number
  timeZone: string
  issuer: LegalParty
  lines: FeeStatementLine[]
}

export interface PlatformFeeAccount {
  organizationId: string
  organizationName: string | null
  currency: string
  billingMode: "MonthlyInvoice" | "PrepaidCredits" | string
  creditBalance: number
  unpaidFeeBalance: number
  gracePeriodEndsAtUtc: string | null
  billingBlocked: boolean
  updatedAtUtc: string
}

export interface ModerationReportSummary {
  id: string
  eventId: string
  eventTitle: string
  eventStatus: string
  organizationId: string
  organizationName: string
  referenceNumber: string
  category: string
  status: string
  details: string
  evidenceUrl: string | null
  reporterEmail: string | null
  reportedAtUtc: string
  slaElapsedMinutes: number
  reviewedAtUtc: string | null
  resolutionNote: string | null
}

export interface FlaggedEventSummary {
  eventId: string
  title: string
  organizationId: string
  organizationName: string
  status: string
  flagReason: string | null
  startAtUtc: string
}

export interface ModerationQueueResponse {
  reports: ModerationReportSummary[]
  flaggedEvents: FlaggedEventSummary[]
}

export interface BlockedIdentity {
  id: string
  kind: string
  maskedHint: string
  sourceOrganizationId: string | null
  reason: string
  blockedAtUtc: string
  isActive: boolean
}

export interface MySecurity {
  staffId: string
  revealsUsed: number
  revealsLimit: number
  exportsUsed: number
  exportsLimit: number
  exportApprovalRequired: boolean
}

export interface StaffAccount {
  id: string
  email: string | null
  displayName: string | null
  lastSeenAtUtc: string
  lockedAtUtc: string | null
  lockedBy: string | null
  lockReason: string | null
}

export interface ExportApproval {
  id: string
  requesterId: string
  requesterName: string | null
  scope: string
  resource: string
  reason: string
  status: "Pending" | "Approved"
  requestedAtUtc: string
  expiresAtUtc: string
}

export interface SecurityLogEntry {
  id: string
  staffId: string
  staffName: string | null
  action: string
  outcome: string
  scope: string | null
  resource: string | null
  reason: string | null
  occurredAtUtc: string
}

/** One export as the API names it: an approval is bound to exactly this scope and these parameters. */
export interface ExportTarget {
  scope: "event-evidence" | "event-transactions" | "fee-statement"
  parameters: Record<string, string>
}

/** The written reason travels in a header (percent-encoded), so it never ends up in a URL. */
const accessReason = (reason: string) => ({ "X-Access-Reason": encodeURIComponent(reason.trim()) })

/** Evently staff only: every call needs a token of the staff realm (staff role, second factor). One host serves all of it. */
export const consoleApi = {
  organizations: (params: { status?: string; search?: string }, signal?: AbortSignal) => {
    const query = new URLSearchParams()
    if (params.status) query.set("status", params.status)
    if (params.search) query.set("search", params.search)
    return api.get<PlatformOrganization[]>(`/console/organizations?${query.toString()}`, signal)
  },
  verify: (id: string) => api.put<void>(`/console/organizations/${id}/verify`, {}),
  suspend: (id: string, reason: string) => api.put<void>(`/console/organizations/${id}/suspend`, { reason }),
  reinstate: (id: string) => api.put<void>(`/console/organizations/${id}/reinstate`, {}),
  revenue: (year: number, signal?: AbortSignal) => api.get<PlatformRevenueRow[]>(`/console/revenue?year=${year}`, signal),
  feeStatement: (year: number, month: number, signal?: AbortSignal) =>
    api.get<FeeStatement>(`/console/fee-statements?year=${year}&month=${month}`, signal),
  downloadFeeStatement: (year: number, month: number, reason: string) =>
    api.download(
      `/console/fee-statements.csv?year=${year}&month=${month}`,
      `evently-fees-${year}-${String(month).padStart(2, "0")}.csv`,
      accessReason(reason)
    ),
  revealSeller: (year: number, month: number, organizationId: string, reason: string) =>
    api.get<LegalParty>(`/console/fee-statements/${year}/${month}/sellers/${organizationId}`, undefined, accessReason(reason)),
  categories: (signal?: AbortSignal) => api.get<CategoryResponse[]>("/console/categories", signal),
  createCategory: (name: string) => api.post<string>("/console/categories", { name }),
  renameCategory: (id: string, name: string) => api.put<void>(`/console/categories/${id}`, { name }),
  archiveCategory: (id: string) => api.delete<void>(`/console/categories/${id}/archive`),
  feeAccounts: (onlyOverdue = false, signal?: AbortSignal) =>
    api.get<PlatformFeeAccount[]>(`/console/fee-accounts?onlyOverdue=${onlyOverdue}`, signal),
  recordFeeSettlement: (organizationId: string, body: { currency: string; amount: number; reference: string }) =>
    api.post<PlatformFeeAccount>(`/console/organizations/${organizationId}/fee-settlements`, body),
  addFeeCredits: (organizationId: string, body: { currency: string; amount: number; reference: string }) =>
    api.post<void>(`/console/organizations/${organizationId}/fee-credits`, body),
  moderationQueue: (params?: { status?: string; category?: string }, signal?: AbortSignal) => {
    const query = new URLSearchParams()
    if (params?.status) query.set("status", params.status)
    if (params?.category) query.set("category", params.category)
    return api.get<ModerationQueueResponse>(`/console/reports?${query.toString()}`, signal)
  },
  dismissReport: (reportId: string, note: string) => api.put<void>(`/console/reports/${reportId}/dismiss`, { note }),
  takedownEvent: (
    eventId: string,
    body: {
      reasonCode: string
      publicNotice: string
      legalBasisRef?: string | null
      reportId?: string | null
      suspendOrganization?: boolean
      blacklistIdentities?: boolean
    }
  ) => api.post<void>(`/console/events/${eventId}/takedown`, body),
  clearEventFlag: (eventId: string) => api.put<void>(`/console/events/${eventId}/clear-flag`, {}),
  blockedIdentities: (activeOnly = true, signal?: AbortSignal) =>
    api.get<BlockedIdentity[]>(`/console/blocked-identities?activeOnly=${activeOnly}`, signal),
  addBlockedIdentity: (body: { kind: number; rawValue: string; reason: string; sourceOrganizationId?: string | null }) =>
    api.post<BlockedIdentity>("/console/blocked-identities", body),
  removeBlockedIdentity: (id: string) => api.delete<void>(`/console/blocked-identities/${id}`),
  revealReporter: (reportId: string, reason: string) =>
    api.get<{ reporterEmail: string | null }>(`/console/reports/${reportId}/reporter`, undefined, accessReason(reason)),
  downloadEventEvidence: (eventId: string, reason: string) =>
    api.download(`/console/events/${eventId}/evidence`, `evently-evidence-${eventId}.json`, accessReason(reason)),
  downloadEventTransactions: (eventId: string, reason: string) =>
    api.download(`/console/events/${eventId}/transactions-evidence`, `evently-transactions-${eventId}.json`, accessReason(reason)),

  mySecurity: (signal?: AbortSignal) => api.get<MySecurity>("/console/security/me", signal),
  staff: (signal?: AbortSignal) => api.get<StaffAccount[]>("/console/security/staff", signal),
  lockStaff: (id: string, reason: string) => api.put<void>(`/console/security/staff/${id}/lock`, { reason }),
  unlockStaff: (id: string, reason: string) => api.put<void>(`/console/security/staff/${id}/unlock`, { reason }),
  exportApprovals: (signal?: AbortSignal) => api.get<ExportApproval[]>("/console/security/approvals", signal),
  requestExport: (target: ExportTarget, reason: string) => api.post<{ id: string }>("/console/security/approvals", { ...target, reason }),
  decideExport: (id: string, approve: boolean) => api.put<void>(`/console/security/approvals/${id}/${approve ? "approve" : "reject"}`, {}),
  securityLog: (page: number, signal?: AbortSignal) => api.get<SecurityLogEntry[]>(`/console/security/log?page=${page}`, signal)
}
