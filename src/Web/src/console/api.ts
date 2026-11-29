import type { CategoryResponse } from "@/features/catalog"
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

/** Evently staff only: every call needs a Console token (staff role, MFA). */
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
  revenue: (year: number, signal?: AbortSignal) => api.ticketing.get<PlatformRevenueRow[]>(`/console/revenue?year=${year}`, signal),
  feeStatement: (year: number, month: number, signal?: AbortSignal) =>
    api.ticketing.get<FeeStatement>(`/console/fee-statements?year=${year}&month=${month}`, signal),
  downloadFeeStatement: (year: number, month: number) =>
    api.ticketing.download(`/console/fee-statements.csv?year=${year}&month=${month}`, `evently-fees-${year}-${String(month).padStart(2, "0")}.csv`),
  categories: (signal?: AbortSignal) => api.get<CategoryResponse[]>("/categories", signal),
  createCategory: (name: string) => api.post<string>("/categories", { name }),
  renameCategory: (id: string, name: string) => api.put<void>(`/categories/${id}`, { name }),
  archiveCategory: (id: string) => api.delete<void>(`/categories/${id}/archive`)
}
