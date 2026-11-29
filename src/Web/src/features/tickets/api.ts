import { api } from "@/shared/lib/http"
import type { MyTicket, TicketResponse, TicketTransfer } from "./types"

export const ticketsApi = {
  /** Tickets I hold now — bought, or accepted from a friend. */
  mine: (signal?: AbortSignal) => api.ticketing.get<MyTicket[]>("/tickets/mine", signal),
  forOrder: (orderId: string, signal?: AbortSignal) =>
    api.ticketing.get<TicketResponse[]>(`/tickets/order/${orderId}`, signal),
  get: (ticketId: string, signal?: AbortSignal) => api.ticketing.get<TicketResponse>(`/tickets/${ticketId}`, signal),
  getByCode: (code: string, signal?: AbortSignal) => api.ticketing.get<TicketResponse>(`/tickets/code/${code}`, signal)
}

/**
 * Two-step, owner-confirmed transfers: offering needs a second factor (the API answers with a
 * step-up challenge otherwise) and nothing moves until the recipient accepts with their verified email.
 */
export const transfersApi = {
  mine: (signal?: AbortSignal) => api.ticketing.get<TicketTransfer[]>("/ticket-transfers", signal),
  offer: (ticketId: string, recipientEmail: string, message?: string) =>
    api.ticketing.post<{ id: string }>(`/tickets/${ticketId}/transfers`, { recipientEmail, message: message || null }),
  accept: (transferId: string) => api.ticketing.put<void>(`/ticket-transfers/${transferId}/accept`),
  decline: (transferId: string) => api.ticketing.put<void>(`/ticket-transfers/${transferId}/decline`),
  cancel: (transferId: string) => api.ticketing.put<void>(`/ticket-transfers/${transferId}/cancel`)
}
