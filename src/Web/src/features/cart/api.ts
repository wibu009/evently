import { api } from "@/shared/lib/http"
import type { Cart } from "./types"
export const cartApi = {
  get: (signal?: AbortSignal) => api.ticketing.get<Cart>("/carts", signal),
  addItem: (body: { ticketTypeId: string; quantity: number }) => api.ticketing.put<void>("/carts/add", body),
  removeItem: (ticketTypeId: string) => api.ticketing.put<void>("/carts/remove", { ticketTypeId }),
  clear: () => api.ticketing.delete<void>("/carts")
}
