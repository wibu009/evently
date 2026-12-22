import { useState } from "react"
import { Link } from "react-router"
import { keepPreviousData, useQuery } from "@tanstack/react-query"
import { ArrowUpRight, ReceiptText } from "lucide-react"

import { EmptyState, ErrorState, LoadingState, PageHeader, PaginationControls, StatusBadge } from "@/shared/components/states"
import { useI18n } from "@/shared/i18n"
import { formatDateTime, formatMoney, formatRelative } from "@/shared/lib/format"
import { cn } from "@/shared/lib/utils"
import { ordersApi } from "../api"

const PAGE_SIZE = 10

export function OrdersPage() {
  const { t } = useI18n()
  const [page, setPage] = useState(1)

  const ordersQuery = useQuery({
    queryKey: ["orders", page],
    queryFn: ({ signal }) => ordersApi.list(page, PAGE_SIZE, signal),
    placeholderData: keepPreviousData
  })

  return (
    <div>
      <PageHeader
        eyebrow={t("customer.ordersEyebrow")}
        title={t("customer.ordersTitle")}
        description="Every checkout, its payment and its tickets. Pending orders hold your seats until the timer runs out."
        actions={
          <Link to="/payments" className="text-sm font-semibold underline decoration-flare decoration-2 underline-offset-4">
            {t("nav.payments")}
          </Link>
        }
      />

      {ordersQuery.isPending ? (
        <LoadingState />
      ) : ordersQuery.isError ? (
        <ErrorState error={ordersQuery.error} onRetry={() => void ordersQuery.refetch()} />
      ) : ordersQuery.data.orders.length === 0 ? (
        <EmptyState
          title={t("customer.ordersEmptyTitle")}
          description={t("customer.ordersEmptyDesc")}
          actionLabel={t("customer.cartBrowseBtn")}
          actionTo="/events"
          icon={<ReceiptText className="size-5" />}
        />
      ) : (
        <div className={cn("transition-opacity", ordersQuery.isPlaceholderData && "opacity-60")}>
          <ul className="border-t-2 border-border-strong">
            {ordersQuery.data.orders.map((order, i) => (
              <li key={order.id} className="animate-rise" style={{ animationDelay: `${Math.min(i, 8) * 40}ms` }}>
                <Link
                  to={`/orders/${order.id}`}
                  className="group grid grid-cols-[1fr_auto] items-center gap-x-4 gap-y-2 border-b-2 border-border py-5 transition-colors hover:bg-secondary/60 sm:grid-cols-[9rem_1fr_9rem_8rem_auto] sm:px-3"
                >
                  <span className="font-mono text-sm font-bold tracking-wider">#{order.id.slice(-8).toUpperCase()}</span>
                  <span className="hidden text-sm text-muted-foreground sm:block">
                    {formatDateTime(order.createdAtUtc)} · {formatRelative(order.createdAtUtc)}
                  </span>
                  <span className="justify-self-start sm:justify-self-auto">
                    <StatusBadge status={order.status} />
                  </span>
                  <span className="text-right font-display text-xl font-extrabold tabular-nums">
                    {formatMoney(order.totalPrice - order.discountAmount, order.currency)}
                  </span>
                  <ArrowUpRight className="hidden size-5 transition-transform group-hover:rotate-45 sm:block" />
                </Link>
              </li>
            ))}
          </ul>
          <PaginationControls page={page} pageSize={PAGE_SIZE} totalCount={ordersQuery.data.totalCount} onPageChange={setPage} />
        </div>
      )}
    </div>
  )
}
