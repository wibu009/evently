import type { RefundHistoryItem } from "@/shared/components/refund-history"
import type { OrganizationEventListStyle, PageAppearanceFields } from "@/shared/events"

export type OrgRole = "Owner" | "Manager" | "Finance" | "DoorStaff"
export type OrgCapability = "View" | "ManageEvents" | "ManagePromotions" | "CheckIn" | "ViewSales" | "ManageFinance" | "ManageMembers"
export type OrgStatus = "Unverified" | "Verified" | "Suspended"

/** What the organization may still put on sale (GET /organizations/{id}/sales-allowance). */
export interface SalesAllowance {
  level: "Starter" | "Established" | "Verified"
  unlimited: boolean
  maxLiveEvents: number | null
  liveEvents: number
  currency: string
  maxPaidValuePerEvent: number | null
  eventPaidValue: number | null
  remainingPaidValue: number | null
  nextLevel: string | null
  completedPaidEventsToNextLevel: number
  nextLevelMaxPaidValuePerEvent: number | null
  verificationRequestedAtUtc: string | null
}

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
  /** This owner loses owner access at the given time (`role` null: leaves the organization). Any owner can stop it. */
  ownerExit: { atUtc: string; role: OrgRole | null } | null
}

export interface Organization extends PageAppearanceFields {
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
  eventListStyle: OrganizationEventListStyle
  logoUrl: string | null
  websiteUrl: string | null
  location: string | null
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
  /** In the usual currency of the seller's country; every currency with sales carries its own plan. */
  feePlan: FeePlan
}

export interface FeePlan {
  currency: string
  freeRevenueThresholdPerYear: number
  rate: number
  fixedPerPaidTicket: number
  capRate: number
}

export interface CurrencyRevenue {
  currency: string
  gross: number
  fees: number
  net: number
  refunded: number
  ticketsSold: number
  freeAllowanceRemaining: number
  feePlan: FeePlan
  events: { eventId: string; title: string; gross: number; fees: number; net: number; ticketsSold: number }[]
  days: { date: string; gross: number; net: number; ticketsSold: number }[]
}

export interface OrganizationOrder {
  orderId: string
  /** Masked; `salesApi.revealBuyerEmail` returns one in full and is logged. */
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

export interface OrderRefunds {
  orderId: string
  paymentId: string | null
  currency: string
  paid: number
  refundable: number
  disputeOpen: boolean
  ticketsIssued: boolean
  tickets: {
    ticketId: string
    ticketType: string
    eventTitle: string
    amount: number
    returned: boolean
    used: boolean
    transferred: boolean
  }[]
  history: RefundHistoryItem[]
}

/** Something an organizer has to do about a refund. */
export interface RefundTask {
  refundId: string
  orderId: string
  paymentId: string | null
  status: "Requested" | "SellerMustPay" | string
  eventTitle: string
  buyerName: string
  /** Masked, like in the order list. */
  buyerEmail: string
  tickets: number
  amount: number
  currency: string
  reason: string | null
  createdAtUtc: string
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
  outcome: "CheckedIn" | "Duplicate" | "Voided" | "WrongEvent" | "Invalid" | "NotFound" | string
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

/* ------------------------------------------------------------- BYOPG & fee billing */

export type PaymentConnectionProvider = "fake" | "stripe" | "payos" | "vnpay" | "stripe-connect"
export type PaymentConnectionMode = "Test" | "Live"
export type PaymentConnectionStatus = "PendingVerification" | "Active" | "NeedsAction" | "Disabled"

export interface PaymentConnection {
  id: string
  organizationId: string
  provider: PaymentConnectionProvider | string
  mode: PaymentConnectionMode | string
  status: PaymentConnectionStatus | string
  displayLabel: string
  supportedCurrencies: string[]
  publishableKey: string | null
  keyHint: string | null
  keyVersion: number
  webhookUrl: string
  lastVerifiedAtUtc: string | null
  lastError: string | null
  cooldownUntilUtc: string | null
  /** New orders are paid through this gateway from then on; until then an owner can still cancel it. */
  activeFromUtc: string | null
  createdAtUtc: string
  updatedAtUtc: string
  /** Stripe account id for connections made with Stripe Connect (no keys stored). */
  externalAccountId: string | null
  /** Where ticket money lands, masked (bank, holder, last digits). */
  payoutDestination: string | null
  /** Evently registered its webhook with the provider; otherwise the seller pastes the URL. */
  webhookAutoRegistered: boolean
}

export interface PaymentProviderOptions {
  stripeConnect: boolean
  payOs: boolean
  fake: boolean
  stripeMode: string
}

export interface GatewayCredentialsBody {
  secretKey?: string | null
  publishableKey?: string | null
  webhookSecret?: string | null
  connectedAccountId?: string | null
  clientId?: string | null
  apiKey?: string | null
  checksumKey?: string | null
  terminalCode?: string | null
}

export interface FeeAccount {
  id: string
  organizationId: string
  currency: string
  billingMode: "MonthlyInvoice" | "PrepaidCredits" | string
  creditBalance: number
  unpaidFeeBalance: number
  gracePeriodEndsAtUtc: string | null
  billingBlocked: boolean
  updatedAtUtc: string
}

export interface FeeSettlement {
  id: string
  organizationId: string
  currency: string
  source: "AutoSplit" | "InvoicePayment" | "CreditTopUp" | string
  amount: number
  reference: string
  recordedBy: string
  occurredAtUtc: string
}

export interface OrganizationFeeAccountOverview {
  accounts: FeeAccount[]
  settlements: FeeSettlement[]
}

export interface PublishAttestationPolicy {
  version: string
  textSha256: string
  clauses: { title: string; body: string }[]
}

