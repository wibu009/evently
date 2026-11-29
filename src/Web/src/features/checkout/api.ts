import { api } from "@/shared/lib/http"

/** Browser-safe gateway configuration served by the API (never contains secrets). */
export interface PaymentClientConfiguration {
  provider: "stripe" | "fake" | string
  publishableKey: string | null
  testMode: boolean
}

export interface PaymentSession {
  paymentId: string
  orderId: string
  provider: string
  clientSecret: string
  amount: number
  currency: string
  paymentDueUtc: string | null
  gatewayStatus: string
  failedAttempts: number
  failureReason: string | null
  publishableKey?: string | null
  checkoutUrl?: string | null
  qrCodeData?: string | null
  testMode?: boolean
  directToSeller?: boolean
  sellerLegalName?: string | null
  /** The seller's connected Stripe account: Stripe.js must confirm the payment on it. */
  stripeAccountId?: string | null
}

export interface PaymentStatus {
  paymentId: string
  orderId: string
  paymentStatus: "Pending" | "Succeeded" | "Canceled" | string
  orderStatus: string
  gatewayStatus: "AwaitingCustomer" | "Processing" | "Declined" | "Succeeded" | "Canceled" | string
  failedAttempts: number
  failureReason: string | null
}

export const checkoutApi = {
  configuration: (signal?: AbortSignal) => api.ticketing.get<PaymentClientConfiguration>("/payments/config", signal),
  /** Opens (or resumes) the gateway session for an order. The amount is fixed server-side. */
  startPayment: (orderId: string) => api.ticketing.post<PaymentSession>(`/orders/${orderId}/payment`),
  /** Server re-reads the outcome from the gateway — the browser's word is never taken for it. */
  syncPayment: (orderId: string) => api.ticketing.post<PaymentStatus>(`/orders/${orderId}/payment/sync`),
  /** Local fake gateway only (404 anywhere else). */
  simulatePayment: (orderId: string, approve: boolean) =>
    api.ticketing.post<PaymentStatus>(`/orders/${orderId}/payment/simulate`, { approve })
}

export const paymentConfigurationQuery = {
  queryKey: ["payment-configuration"] as const,
  queryFn: ({ signal }: { signal: AbortSignal }) => checkoutApi.configuration(signal),
  staleTime: 10 * 60_000
}
