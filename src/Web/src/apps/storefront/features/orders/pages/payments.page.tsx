import { useState } from "react"
import { Link } from "react-router"
import { keepPreviousData, useQuery } from "@tanstack/react-query"
import { ArrowUpRight, Wallet } from "lucide-react"

import { EmptyState, ErrorState, LoadingState, PageHeader, PaginationControls, StatusBadge } from "@/shared/components/states"
import { formatDateTime, formatMoney } from "@/shared/lib/format"
import { cn } from "@/shared/lib/utils"
import { paymentsApi } from "../api"

const PAGE_SIZE = 10

/**
 * Read-only payment history. Refunds are never self-served from here: a customer cancels the
 * order (the saga refunds it), and partial refunds are an operator action in Backstage.
 */
export function PaymentsPage() {
  const [page, setPage] = useState(1)

  const paymentsQuery = useQuery({
    queryKey: ["payments", page],
    queryFn: ({ signal }) => paymentsApi.list(page, PAGE_SIZE, signal),
    placeholderData: keepPreviousData
  })

  return (
    <div>
      <PageHeader
        eyebrow="Your account"
        title="Payments"
        description="Money in, money back. To get a refund, cancel the order it belongs to."
      />

      {paymentsQuery.isPending ? (
        <LoadingState />
      ) : paymentsQuery.isError ? (
        <ErrorState error={paymentsQuery.error} onRetry={() => void paymentsQuery.refetch()} />
      ) : paymentsQuery.data.payments.length === 0 ? (
        <EmptyState title="No payments yet" description="Payments appear once you pay for an order." icon={<Wallet className="size-5" />} />
      ) : (
        <div className={cn("transition-opacity", paymentsQuery.isPlaceholderData && "opacity-60")}>
          <div className="overflow-x-auto rounded-lg border-2 border-border-strong">
            <table className="w-full min-w-[40rem] text-sm">
              <thead className="border-b-2 border-border-strong bg-secondary/60 text-left">
                <tr className="font-mono text-[10px] tracking-[0.16em] uppercase">
                  <th className="px-4 py-3">Date</th>
                  <th className="px-4 py-3">Order</th>
                  <th className="px-4 py-3">Status</th>
                  <th className="px-4 py-3 text-right">Amount</th>
                  <th className="px-4 py-3 text-right">Refunded</th>
                </tr>
              </thead>
              <tbody>
                {paymentsQuery.data.payments.map((payment) => (
                  <tr key={payment.id} className="border-b border-border last:border-b-0">
                    <td className="px-4 py-3 whitespace-nowrap text-muted-foreground">{formatDateTime(payment.paidAtUtc ?? payment.createdAtUtc)}</td>
                    <td className="px-4 py-3">
                      <Link to={`/orders/${payment.orderId}`} className="inline-flex items-center gap-1 font-mono font-semibold hover:underline">
                        #{payment.orderId.slice(-8).toUpperCase()} <ArrowUpRight className="size-3" />
                      </Link>
                    </td>
                    <td className="px-4 py-3">
                      <StatusBadge status={payment.amountRefunded > 0 && payment.amountRefunded < payment.amount ? "PartiallyRefunded" : payment.amountRefunded > 0 ? "Refunded" : payment.status} />
                    </td>
                    <td className="px-4 py-3 text-right font-mono tabular-nums">{formatMoney(payment.amount, payment.currency)}</td>
                    <td className="px-4 py-3 text-right font-mono text-muted-foreground tabular-nums">
                      {payment.amountRefunded > 0 ? `−${formatMoney(payment.amountRefunded, payment.currency)}` : "—"}
                    </td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
          <PaginationControls page={page} pageSize={PAGE_SIZE} totalCount={paymentsQuery.data.totalCount} onPageChange={setPage} />
        </div>
      )}
    </div>
  )
}
