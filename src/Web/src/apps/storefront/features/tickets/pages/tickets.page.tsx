import { useState } from "react"
import { Link } from "react-router"
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { toast } from "sonner"
import { ArrowUpRight, QrCode, Send, Ticket as TicketIcon } from "lucide-react"


import { ticketsApi, transfersApi } from "../api"
import { TicketPass } from "../ticket-pass"
import { EmptyState, ErrorState, LoadingState, PageHeader } from "@/shared/components/states"
import { Button } from "@/shared/ui/button"
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/shared/ui/dialog"
import { Input } from "@/shared/ui/input"
import { Label } from "@/shared/ui/label"
import { errorMessage } from "@/shared/lib/http"
import { useTicketTypeInfo } from "@/apps/storefront/features/catalog"
import { useI18n } from "@/shared/i18n"
function TransferDialog({ ticketId, pending, onDone }: { ticketId: string; pending: boolean; onDone: () => void }) {
  const [open, setOpen] = useState(false)
  const [email, setEmail] = useState("")
  const [message, setMessage] = useState("")
  const valid = /^[^@\s]+@[^@\s]+\.[^@\s]+$/.test(email.trim())

  const offer = useMutation({
    mutationFn: () => transfersApi.offer(ticketId, email.trim(), message.trim()),
    onSuccess: () => {
      toast.success("Offer sent", {
        description: "The ticket stays yours until they accept. We emailed you both — cancel any time from Transfers."
      })
      setOpen(false)
      setEmail("")
      setMessage("")
      onDone()
    },
    onError: (error) => toast.error(errorMessage(error, "Could not send the ticket"))
  })

  if (pending) {
    return (
      <Button asChild variant="ghost" size="sm">
        <Link to="/transfers">
          <Send className="size-3.5" /> Offer pending
        </Link>
      </Button>
    )
  }

  return (
    <Dialog open={open} onOpenChange={setOpen}>
      <Button variant="ghost" size="sm" onClick={() => setOpen(true)}>
        <Send className="size-3.5" /> Send to a friend
      </Button>
      <DialogContent className="sm:max-w-md">
        <DialogHeader>
          <DialogTitle className="font-display text-2xl font-extrabold tracking-tight">Pass it on</DialogTitle>
          <DialogDescription className="leading-relaxed">
            We’ll ask for your second factor, then email the offer. The ticket only moves when they sign in with this address and accept —
            and it gets a brand-new QR code, so old screenshots stop working.
          </DialogDescription>
        </DialogHeader>
        <div className="space-y-4">
          <div className="space-y-1.5">
            <Label htmlFor="transfer-email">Their email</Label>
            <Input id="transfer-email" type="email" autoComplete="email" placeholder="friend@example.com" value={email} onChange={(e) => setEmail(e.target.value)} />
          </div>
          <div className="space-y-1.5">
            <Label htmlFor="transfer-message">Message (optional)</Label>
            <Input id="transfer-message" maxLength={280} placeholder="Have fun!" value={message} onChange={(e) => setMessage(e.target.value)} />
          </div>
        </div>
        <DialogFooter className="flex-col gap-2 sm:flex-row">
          <Button variant="outline" onClick={() => setOpen(false)}>
            Cancel
          </Button>
          <Button disabled={offer.isPending || !valid} onClick={() => offer.mutate()}>
            {offer.isPending ? "Sending…" : "Send offer"}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  )
}

export function TicketsPage() {
  const { t } = useI18n()
  const queryClient = useQueryClient()
  const ticketsQuery = useQuery({
    queryKey: ["tickets", "mine"],
    queryFn: ({ signal }) => ticketsApi.mine(signal),
    // A code that is about to open appears by itself, without a reload at the door.
    refetchInterval: (query) =>
      query.state.data?.some((tk) => !tk.code && new Date(tk.codeVisibleFromUtc).getTime() - Date.now() < 3_600_000) ? 60_000 : false
  })
  const transfers = useQuery({ queryKey: ["ticket-transfers"], queryFn: ({ signal }) => transfersApi.mine(signal) })
  const tickets = ticketsQuery.data ?? []
  const { lookup } = useTicketTypeInfo(
    tickets.map((tk) => tk.ticketTypeId),
    Object.fromEntries(tickets.map((tk) => [tk.ticketTypeId, tk.eventId]))
  )
  const waiting = transfers.data?.filter((tr) => tr.direction === "Incoming" && tr.status === "Pending").length ?? 0

  const refresh = () => {
    void queryClient.invalidateQueries({ queryKey: ["tickets"] })
    void queryClient.invalidateQueries({ queryKey: ["ticket-transfers"] })
  }

  return (
    <div>
      <PageHeader
        title={t("customer.ticketsTitle")}
        eyebrow={`${t("customer.ticketsEyebrow")} · ${tickets.filter((tk) => !tk.archived).length}`}
        description={t("customer.ticketsDesc")}
      />

      {waiting > 0 && (
        <Link
          to="/transfers"
          className="mb-6 flex items-center justify-between gap-3 rounded-lg border-2 border-border-strong bg-volt px-5 py-4 font-semibold text-volt-ink shadow-hard-sm"
        >
          <span className="flex items-center gap-2">
            <Send className="size-4" /> {waiting === 1 ? "Someone sent you a ticket" : `${waiting} tickets are waiting for you`}
          </span>
          <ArrowUpRight className="size-4" />
        </Link>
      )}

      {ticketsQuery.isPending ? (
        <LoadingState rows={6} />
      ) : ticketsQuery.isError ? (
        <ErrorState error={ticketsQuery.error} onRetry={refresh} />
      ) : tickets.length === 0 ? (
        <EmptyState
          title={t("customer.ticketsEmptyTitle")}
          description={t("customer.ticketsEmptyDesc")}
          actionLabel={t("customer.cartBrowseBtn")}
          actionTo="/events"
          icon={<TicketIcon className="size-5" />}
        />
      ) : (
        <div className="grid grid-cols-1 gap-6 sm:grid-cols-2 xl:grid-cols-3">
          {tickets.map((ticket, i) => {
            const info = lookup(ticket.ticketTypeId)
            return (
              <TicketPass
                key={ticket.id}
                code={ticket.code}
                codeVisibleFromUtc={ticket.codeVisibleFromUtc}
                ticketTypeName={info.name}
                event={info.event}
                voided={ticket.archived}
                className="animate-rise"
                style={{ animationDelay: `${Math.min(i, 8) * 55}ms` }}
                footer={
                  <div className="flex items-center justify-between">
                    {ticket.receivedByTransfer ? (
                      <span className="inline-flex items-center gap-1 text-xs font-semibold text-muted-foreground">
                        <QrCode className="size-3" /> Received from a friend
                      </span>
                    ) : (
                      <Link to={`/orders/${ticket.orderId}`} className="inline-flex items-center gap-1 text-xs font-semibold underline-offset-4 hover:underline">
                        Order #{ticket.orderId.slice(-6).toUpperCase()} <ArrowUpRight className="size-3" />
                      </Link>
                    )}
                    {!ticket.archived && <TransferDialog ticketId={ticket.id} pending={ticket.transferPending} onDone={refresh} />}
                  </div>
                }
              />
            )
          })}
        </div>
      )}
    </div>
  )
}
