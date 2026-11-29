import { api } from "@/shared/lib/http"
import type { WaitingListEntryResponse } from "./types"
export const waitingListApi = {
  myEntries: (signal?: AbortSignal) => api.ticketing.get<WaitingListEntryResponse[]>("/waiting-lists", signal),
  join: (ticketTypeId: string) => api.ticketing.put<void>(`/waiting-lists/${ticketTypeId}/join`),
  leave: (ticketTypeId: string) => api.ticketing.put<void>(`/waiting-lists/${ticketTypeId}/leave`)
}
