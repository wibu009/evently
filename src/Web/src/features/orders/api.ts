import { api } from "@/shared/lib/http"
import type { GetOrdersResponse, GetPaymentsResponse, OrderResponse, PaymentResponse, OrderReceipt } from "./types"

export const ordersApi = {
  checkout: (promoCode?: string) =>
    api.ticketing
      .post<{ id: string }>("/orders", promoCode ? { promoCode } : { promoCode: null })
      .then((body) => body.id),
  list: (page = 1, pageSize = 10, signal?: AbortSignal) =>
    api.ticketing.get<GetOrdersResponse>(`/orders?page=${page}&pageSize=${pageSize}`, signal),
  get: (orderId: string, signal?: AbortSignal) => api.ticketing.get<OrderResponse>(`/orders/${orderId}`, signal),
  receipt: (orderId: string, signal?: AbortSignal) => api.ticketing.get<OrderReceipt>(`/orders/${orderId}/receipt`, signal),
  /** Asks the fulfilment saga to cancel (unpaid: release, paid: refund). Answers 202; poll the order. */
  cancel: (orderId: string, reason?: string) => api.ticketing.put<void>(`/orders/${orderId}/cancel`, { reason: reason ?? null })
}

export const paymentsApi = {
  list: (page = 1, pageSize = 10, signal?: AbortSignal) =>
    api.ticketing.get<GetPaymentsResponse>(`/payments?page=${page}&pageSize=${pageSize}`, signal),
  get: (paymentId: string, signal?: AbortSignal) => api.ticketing.get<PaymentResponse>(`/payments/${paymentId}`, signal)
}
