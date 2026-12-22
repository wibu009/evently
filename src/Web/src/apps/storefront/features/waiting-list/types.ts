export interface WaitingListEntryResponse {
  id: string
  ticketTypeId: string
  status: string
  createdAtUtc: string
  notifiedAtUtc: string | null
}
