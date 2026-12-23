import { api } from "@/shared/lib/http"
import type { GetOrdersResponse, GetPaymentsResponse, OrderResponse, PaymentResponse, OrderReceipt, RefundOptions, RefundResult } from "./types"

export const ordersApi = {
  checkout: (promoCode?: string) =>
    api.ticketing
      .post<{ id: string }>("/orders", promoCode ? { promoCode } : { promoCode: null })
      .then((body) => body.id),
  list: (page = 1, pageSize = 10, signal?: AbortSignal) =>
    api.ticketing.get<GetOrdersResponse>(`/orders?page=${page}&pageSize=${pageSize}`, signal),
  get: (orderId: string, signal?: AbortSignal) => api.ticketing.get<OrderResponse>(`/orders/${orderId}`, signal),
  receipt: (orderId: string, signal?: AbortSignal) => api.ticketing.get<OrderReceipt>(`/orders/${orderId}/receipt`, signal),
  /** Which tickets can go back, for how much, and what became of earlier refunds. */
  refundOptions: (orderId: string, signal?: AbortSignal) => api.ticketing.get<RefundOptions>(`/orders/${orderId}/refund-options`, signal),
  /** The server decides by the event's policy: refunded at once, or a request the organizer answers. */
  refund: (orderId: string, ticketIds: string[], reason?: string) =>
    api.ticketing.post<RefundResult>(`/orders/${orderId}/refunds`, { ticketIds, reason: reason ?? null }),
  /** Asks the fulfilment saga to release an unpaid order. Answers 202; poll the order. */
  cancel: (orderId: string, reason?: string) => api.ticketing.put<void>(`/orders/${orderId}/cancel`, { reason: reason ?? null })
}

export const paymentsApi = {
  list: (page = 1, pageSize = 10, signal?: AbortSignal) =>
    api.payments.get<GetPaymentsResponse>(`/payments?page=${page}&pageSize=${pageSize}`, signal),
  get: (paymentId: string, signal?: AbortSignal) => api.payments.get<PaymentResponse>(`/payments/${paymentId}`, signal)
}
