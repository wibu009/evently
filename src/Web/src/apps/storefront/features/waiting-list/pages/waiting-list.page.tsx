import { Link } from "react-router"
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { BellRing } from "lucide-react"
import { toast } from "sonner"

import { useTicketTypeInfo } from "@/apps/storefront/features/catalog"
import { EmptyState, ErrorState, LoadingState, PageHeader, StatusBadge } from "@/shared/components/states"
import { useI18n } from "@/shared/i18n"
import { formatRelative } from "@/shared/lib/format"
import { errorMessage } from "@/shared/lib/http"
import { Button } from "@/shared/ui/button"
import { waitingListApi } from "../api"

export function WaitingListPage() {
  const { t } = useI18n()
  const queryClient = useQueryClient()

  const entriesQuery = useQuery({
    queryKey: ["waiting-list"],
    queryFn: ({ signal }) => waitingListApi.myEntries(signal)
  })

  const entries = (entriesQuery.data ?? []).filter((e) => e.status !== "Removed")
  const { lookup } = useTicketTypeInfo(entries.map((e) => e.ticketTypeId))

  const leave = useMutation({
    mutationFn: waitingListApi.leave,
    onSuccess: () => {
      toast.info(t("eventDetail.waitlistLeft"))
      void queryClient.invalidateQueries({ queryKey: ["waiting-list"] })
    },
    onError: (error) => toast.error(errorMessage(error))
  })

  return (
    <div>
      <PageHeader
        eyebrow={t("customer.waitingListEyebrow")}
        title={t("customer.waitingListTitle")}
        description="Sold-out tickets you’re queued for. When seats come back, the first in line hears first."
      />

      {entriesQuery.isPending ? (
        <LoadingState />
      ) : entriesQuery.isError ? (
        <ErrorState error={entriesQuery.error} onRetry={() => void entriesQuery.refetch()} />
      ) : entries.length === 0 ? (
        <EmptyState
          title={t("customer.waitingListEmptyTitle")}
          description={t("customer.waitingListEmptyDesc")}
          actionLabel={t("customer.cartBrowseBtn")}
          actionTo="/events"
          icon={<BellRing className="size-5" />}
        />
      ) : (
        <ul className="grid gap-4 md:grid-cols-2">
          {entries.map((entry, i) => {
            const info = lookup(entry.ticketTypeId)
            return (
              <li
                key={entry.id}
                className="ticket-edge animate-rise flex items-center justify-between gap-4 bg-card p-5"
                style={{ animationDelay: `${i * 50}ms` }}
              >
                <div className="min-w-0">
                  <p className="label-micro">Queued {formatRelative(entry.createdAtUtc)}</p>
                  {info.event ? (
                    <Link to={`/events/${info.event.id}`} className="mt-1 block truncate font-display text-xl font-extrabold tracking-tight hover:underline">
                      {info.event.title}
                    </Link>
                  ) : (
                    <p className="mt-1 font-display text-xl font-extrabold tracking-tight">…</p>
                  )}
                  <p className="truncate text-sm text-muted-foreground">{info.name}</p>
                  <StatusBadge status={entry.status} className="mt-3" />
                </div>
                {entry.status === "Waiting" && (
                  <Button variant="outline" size="sm" disabled={leave.isPending} onClick={() => leave.mutate(entry.ticketTypeId)}>
                    Leave
                  </Button>
                )}
              </li>
            )
          })}
        </ul>
      )}
    </div>
  )
}
