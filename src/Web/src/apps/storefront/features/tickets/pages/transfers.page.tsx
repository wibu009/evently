import { Link } from "react-router"
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { toast } from "sonner"
import { ArrowDownLeft, ArrowUpRight, Check, Clock, Inbox, MailWarning, X } from "lucide-react"

import { useAuthContext } from "@/shared/auth"
import { transfersApi } from "../api"
import type { TicketTransfer } from "../types"
import { EmptyState, ErrorState, LoadingState, PageHeader } from "@/shared/components/states"
import { useI18n } from "@/shared/i18n"
import { Button } from "@/shared/ui/button"
import { formatDateTime, formatEventDate, formatRelative } from "@/shared/lib/format"
import { errorMessage } from "@/shared/lib/http"
import { cn } from "@/shared/lib/utils"

const statusTone: Record<TicketTransfer["status"], string> = {
  Pending: "border-volt bg-volt text-volt-ink",
  Accepted: "border-success text-success",
  Declined: "border-border text-muted-foreground",
  Canceled: "border-border text-muted-foreground",
  Expired: "border-border text-muted-foreground"
}

const doneMessage = {
  accept: "The ticket is yours — with a fresh QR code",
  decline: "Offer declined",
  cancel: "Offer canceled — the ticket is still yours"
} as const

function TransferRow({ transfer }: { transfer: TicketTransfer }) {
  const queryClient = useQueryClient()
  const refresh = () => {
    void queryClient.invalidateQueries({ queryKey: ["ticket-transfers"] })
    void queryClient.invalidateQueries({ queryKey: ["tickets"] })
  }
  const act = useMutation({
    mutationFn: (action: keyof typeof doneMessage) => transfersApi[action](transfer.id),
    onSuccess: (_, action) => {
      toast.success(doneMessage[action])
      refresh()
    },
    onError: (error) => {
      toast.error(errorMessage(error, "That did not work"))
      refresh()
    }
  })
  const incoming = transfer.direction === "Incoming"
  const open = transfer.status === "Pending"

  return (
    <li className="ticket-edge grid gap-4 bg-card p-5 sm:grid-cols-[auto_1fr_auto] sm:items-center">
      <span className={cn("flex size-11 items-center justify-center rounded-full border-2 border-border-strong", incoming ? "bg-volt text-volt-ink" : "bg-muted")}>
        {incoming ? <ArrowDownLeft className="size-5" /> : <ArrowUpRight className="size-5" />}
      </span>
      <div className="min-w-0">
        <p className="flex flex-wrap items-center gap-2">
          <Link to={`/events/${transfer.eventId}`} className="font-display text-xl font-extrabold tracking-tight hover:underline">
            {transfer.eventTitle}
          </Link>
          <span className={cn("rounded-full border-2 px-2 py-0.5 font-mono text-[10px] font-bold tracking-widest uppercase", statusTone[transfer.status])}>
            {transfer.status}
          </span>
        </p>
        <p className="mt-1 text-sm text-muted-foreground">
          {transfer.ticketTypeName} · {formatEventDate(transfer.eventStartsAtUtc)} ·{" "}
          {incoming ? (
            <>
              from <strong className="text-foreground">{transfer.fromName}</strong>
            </>
          ) : (
            <>
              to <strong className="text-foreground">{transfer.recipientEmail}</strong>
            </>
          )}
        </p>
        {transfer.message && <p className="mt-2 border-l-2 border-border-strong pl-3 text-sm italic">“{transfer.message}”</p>}
        {open && (
          <p className="mt-2 flex items-center gap-1 font-mono text-xs text-muted-foreground">
            <Clock className="size-3" /> Expires {formatRelative(transfer.expiresAtUtc)} ({formatDateTime(transfer.expiresAtUtc)})
          </p>
        )}
      </div>
      {open && (
        <div className="flex gap-2">
          {incoming ? (
            <>
              <Button variant="volt" disabled={act.isPending} onClick={() => act.mutate("accept")}>
                <Check /> Accept
              </Button>
              <Button variant="outline" disabled={act.isPending} onClick={() => act.mutate("decline")}>
                <X /> Decline
              </Button>
            </>
          ) : (
            <Button variant="outline" disabled={act.isPending} onClick={() => act.mutate("cancel")}>
              Cancel offer
            </Button>
          )}
        </div>
      )}
    </li>
  )
}

/** Offers sent and received. Accepting needs a sign-in with the exact (verified) email it was sent to. */
export function TransfersPage() {
  const { t } = useI18n()
  const { user } = useAuthContext()
  const transfers = useQuery({ queryKey: ["ticket-transfers"], queryFn: ({ signal }) => transfersApi.mine(signal), refetchInterval: 30_000 })
  const emailVerified = user?.emailVerified !== false

  return (
    <div>
      <PageHeader title={t("customer.transfersTitle")} eyebrow={t("customer.transfersEyebrow")} description="Tickets friends sent you, and the ones you’re passing on. Nothing moves until the recipient accepts." />

      {!emailVerified && (
        <p className="mb-6 flex items-center gap-2 rounded-md border-2 border-warning/60 bg-warning/10 px-4 py-3 text-sm font-medium">
          <MailWarning className="size-4 shrink-0 text-warning" /> Verify your email address to send or receive tickets — check your inbox for the link.
        </p>
      )}

      {transfers.isPending ? (
        <LoadingState rows={3} />
      ) : transfers.isError ? (
        <ErrorState error={transfers.error} onRetry={() => void transfers.refetch()} />
      ) : transfers.data.length === 0 ? (
        <EmptyState icon={<Inbox className="size-5" />} title={t("customer.transfersEmptyTitle")} description={t("customer.transfersEmptyDesc")} actionLabel={t("nav.myTickets")} actionTo="/tickets" />
      ) : (
        <ul className="space-y-4">
          {transfers.data.map((tr) => (
            <TransferRow key={tr.id} transfer={tr} />
          ))}
        </ul>
      )}
    </div>
  )
}
