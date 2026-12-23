import type { RefundHistoryItem } from "@/shared/components/refund-history"

export type OrderStatus = "Pending" | "Paid" | "Refunded" | "Canceled" | "Expired"

/** States of the server-side order fulfilment saga. */
export type FulfillmentState =
  | "AwaitingPayment"
  | "Releasing"
  | "Paid"
  | "Fulfilled"
  | "Expired"
  | "Canceled"
  | "Refunding"
  | "Refunded"

export interface OrderItemResponse {
  orderItemId: string
  orderId: string
  ticketTypeId: string
  quantity: number
  unitPrice: number
  price: number
  currency: string
}

export interface OrderResponse {
  id: string
  customerId: string
  status: OrderStatus | string
  totalPrice: number
  discountAmount: number
  currency: string
  createdAtUtc: string
  orderItems?: OrderItemResponse[]
  paymentDueUtc?: string | null
  fulfillmentState?: FulfillmentState | string | null
  payment?: OrderPaymentSummary | null
}

export interface OrderPaymentSummary {
  paymentId: string
  provider: string
  status: "Pending" | "Succeeded" | "Failed" | "Canceled" | string
  failedAttempts: number
  failureReason: string | null
  amountRefunded: number
}

export interface GetOrdersResponse {
  page: number
  pageSize: number
  totalCount: number
  orders: OrderResponse[]
}

export interface PaymentResponse {
  id: string
  orderId: string
  transactionReference: string | null
  amount: number
  currency: string
  status: string
  amountRefunded: number
  failureReason: string | null
  createdAtUtc: string
  paidAtUtc: string | null
  refundedAtUtc: string | null
}

export interface GetPaymentsResponse {
  page: number
  pageSize: number
  totalCount: number
  payments: PaymentResponse[]
}

/** A legal party on a document: the seller of record or the marketplace. */
export interface ReceiptParty {
  legalName: string
  tradingName: string | null
  countryCode: string
  taxId: string | null
  address: string
  email: string
  entityType: "Individual" | "Business"
  vatRegistered: boolean
}

/** The fan's receipt, issued in the seller of record's name (Evently is the marketplace). */
export interface OrderReceipt {
  receiptNumber: string
  orderId: string
  status: string
  orderedAtUtc: string
  paidAtUtc: string | null
  seller: ReceiptParty | null
  marketplace: ReceiptParty
  buyer: { name: string; email: string }
  lines: { eventTitle: string; eventStartsAtUtc: string; venue: string; ticketType: string; quantity: number; unitPrice: number; amount: number }[]
  subtotal: number
  discount: number
  total: number
  refunded: number
  currency: string
  paymentReference: string | null
  /** The seller's zone, frozen with the order: the receipt's dates are printed there. */
  timeZone: string
  paymentProvider?: string | null
  directToSeller?: boolean
}

export interface RefundOptionTicket {
  ticketId: string
  ticketType: string
  eventId: string
  eventTitle: string
  /** What was paid for it, after discounts. */
  amount: number
  policy: string
  decision: "Automatic" | "OnRequest" | "No"
  /** Error code behind a "No". */
  why: string | null
  automaticUntilUtc: string | null
}

export interface RefundOptions {
  currency: string
  refundable: number
  /** Error code that stops every refund of this order for now. */
  blocked: string | null
  tickets: RefundOptionTicket[]
  history: RefundHistoryItem[]
  sellerName: string | null
  sellerContact: string | null
}

export interface RefundResult {
  id: string
  status: "Requested" | "Processing" | string
  amount: number
  currency: string
}
