export interface TicketResponse {
  id: string
  customerId: string
  orderId: string
  eventId: string
  ticketTypeId: string
  code: string
  createdAtUtc: string
}

export type TransferStatus = "Pending" | "Accepted" | "Declined" | "Canceled" | "Expired"

export interface TicketTransfer {
  id: string
  ticketId: string
  eventId: string
  eventTitle: string
  eventStartsAtUtc: string
  ticketTypeName: string
  direction: "Outgoing" | "Incoming"
  fromName: string
  recipientEmail: string
  status: TransferStatus
  message: string | null
  createdAtUtc: string
  expiresAtUtc: string
  completedAtUtc: string | null
}

export interface MyTicket {
  id: string
  orderId: string
  eventId: string
  ticketTypeId: string
  code: string
  createdAtUtc: string
  archived: boolean
  transferPending: boolean
  receivedByTransfer: boolean
}
