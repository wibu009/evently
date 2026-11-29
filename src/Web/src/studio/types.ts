export type OrgRole = "Owner" | "Manager" | "Finance" | "DoorStaff"
export type OrgCapability = "View" | "ManageEvents" | "ManagePromotions" | "CheckIn" | "ViewSales" | "ManageFinance" | "ManageMembers"
export type OrgStatus = "Unverified" | "Verified" | "Suspended"

export interface MyOrganization {
  id: string
  name: string
  slug: string
  status: OrgStatus
  role: OrgRole
}

export interface OrganizationMember {
  memberId: string
  userId: string | null
  email: string
  role: OrgRole
  pending: boolean
}

export interface Organization {
  id: string
  name: string
  slug: string
  description: string | null
  status: OrgStatus
  myRole: OrgRole
  myCapabilities: OrgCapability[]
  members: OrganizationMember[]
  /** Legal seller on file and current seller agreement accepted: paid tickets can go on sale. */
  canSellPaidTickets: boolean
}

export interface ManagedEventRow {
  id: string
  categoryId: string
  title: string
  description: string
  location: string
  startAtUtc: string
  endAtUtc: string | null
  status: "Draft" | "Published" | "Completed" | "Canceled" | string
  coverImageUrl: string | null
  accentColor: string | null
}

export interface EventStatistics {
  eventId: string
  title: string
  ticketsSold: number
  attendeesCheckedIn: number
  duplicateCheckInTickets: unknown[]
  invalidCheckInTickets: unknown[]
}

export interface PromoCode {
  id: string
  code: string
  discountType: "Percentage" | "FixedAmount" | string
  discountValue: number
  currency: string
  maxRedemptions: number | null
  timesRedeemed: number
  validFromUtc: string
  validUntilUtc: string | null
}

export interface PromoCodesPage {
  page: number
  pageSize: number
  totalCount: number
  promoCodes: PromoCode[]
}

export interface RevenueSummary {
  year: number
  currencies: CurrencyRevenue[]
  feePlan: { freeRevenueThresholdPerYear: number; rate: number; fixedPerPaidTicket: number; capRate: number }
}

export interface CurrencyRevenue {
  currency: string
  gross: number
  fees: number
  net: number
  refunded: number
  ticketsSold: number
  freeAllowanceRemaining: number
  events: { eventId: string; title: string; gross: number; fees: number; net: number; ticketsSold: number }[]
  days: { date: string; gross: number; net: number; ticketsSold: number }[]
}

export interface OrganizationOrder {
  orderId: string
  buyerEmail: string
  buyerName: string
  status: string
  total: number
  discount: number
  currency: string
  tickets: number
  createdAtUtc: string
  paymentId: string | null
  paymentStatus: string | null
  refundable: number
  platformFee: number
}

export interface OrdersPage {
  items: OrganizationOrder[]
  nextCursor: string | null
}

export interface AuditEntry {
  id: string
  actorId: string
  action: string
  targetId: string | null
  outcome: "Succeeded" | "Denied" | "Failed"
  detail: string | null
  occurredAtUtc: string
}

export interface CheckInResult {
  outcome: "CheckedIn" | "Duplicate" | "WrongEvent" | "Invalid" | "NotFound" | string
  attendeeId: string | null
  eventId: string | null
}

/* ------------------------------------------------------------- seller of record */

export type SellerEntityType = "Individual" | "Business"

/** A legal party on a document (seller of record, marketplace, buyer). */
export interface LegalParty {
  legalName: string
  tradingName: string | null
  countryCode: string
  taxId: string | null
  address: string
  email: string
  entityType: SellerEntityType
  vatRegistered: boolean
}

export interface SellerDetails {
  entityType: SellerEntityType
  legalName: string
  countryCode: string
  taxId: string | null
  address: string
  billingEmail: string
  vatRegistered: boolean
  /** IANA zone the seller's statement months are cut in. */
  timeZone: string
}

/** The server-owned seller agreement; an acceptance quotes its version and SHA-256. */
export interface SellerAgreementText {
  version: string
  textSha256: string
  clauses: { title: string; body: string }[]
}

export interface SellerProfile {
  seller: SellerDetails | null
  currentAgreementVersion: string
  acceptedAgreementVersion: string | null
  agreementAcceptedAtUtc: string | null
  canSellPaidTickets: boolean
  updatedAtUtc: string | null
}

export interface StatementMonth {
  month: number
  tickets: number
  sales: number
  refunds: number
  gross: number
  fees: number
  net: number
  orders: number
}

export interface SellerStatement {
  year: number
  timeZone: string
  seller: LegalParty | null
  marketplace: LegalParty
  currencies: { currency: string; months: StatementMonth[]; totals: Omit<StatementMonth, "month"> }[]
  generatedAtUtc: string
}
