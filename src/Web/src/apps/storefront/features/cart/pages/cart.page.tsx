import { useState } from "react"
import { Link, useNavigate } from "react-router"
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { toast } from "sonner"
import { ArrowRight, ShieldCheck, ShoppingBag, Tag, Timer, Trash2 } from "lucide-react"

import { cartApi } from "../api"
import { ordersApi } from "@/apps/storefront/features/orders"
import { EventPoster } from "@/shared/brand/poster"
import { EmptyState, ErrorState, LoadingState, PageHeader, SummaryRow } from "@/shared/components/states"
import { Button } from "@/shared/ui/button"
import { Input } from "@/shared/ui/input"
import { Skeleton } from "@/shared/ui/skeleton"
import { dateParts, useTicketTypeInfo, venueOf } from "@/apps/storefront/features/catalog"
import { RefundPromise } from "@/shared/components/refund-promise"
import { useI18n } from "@/shared/i18n"
import { formatMoney } from "@/shared/lib/format"
import { errorMessage } from "@/shared/lib/http"
export function CartPage() {
  const { t } = useI18n()
  const queryClient = useQueryClient()
  const navigate = useNavigate()
  const [promoCode, setPromoCode] = useState("")

  const cartQuery = useQuery({
    queryKey: ["cart"],
    queryFn: ({ signal }) => cartApi.get(signal)
  })

  const items = cartQuery.data?.items ?? []
  const { lookup } = useTicketTypeInfo(items.map((i) => i.ticketTypeId))

  const invalidate = () => void queryClient.invalidateQueries({ queryKey: ["cart"] })

  const removeMutation = useMutation({
    mutationFn: cartApi.removeItem,
    onSuccess: invalidate,
    onError: (error) => toast.error(errorMessage(error, t("cart.removeFailed")))
  })

  const clearMutation = useMutation({
    mutationFn: cartApi.clear,
    onSuccess: () => {
      toast.info(t("cart.cleared"))
      invalidate()
    },
    onError: (error) => toast.error(errorMessage(error, t("cart.clearFailed")))
  })

  const checkoutMutation = useMutation({
    mutationFn: () => ordersApi.checkout(promoCode.trim() || undefined),
    onSuccess: (orderId) => {
      toast.success(t("cart.reserved"), { description: t("cart.reservedDesc") })
      void queryClient.invalidateQueries({ queryKey: ["cart"] })
      void queryClient.invalidateQueries({ queryKey: ["orders"] })
      void navigate(`/orders/${orderId}`)
    },
    onError: (error) => toast.error(errorMessage(error, t("cart.checkoutFailed")))
  })

  if (cartQuery.isPending) {
    return (
      <>
        <PageHeader title={t("customer.cartTitle")} eyebrow={t("customer.cartEyebrow")} />
        <LoadingState rows={3} />
      </>
    )
  }

  if (cartQuery.isError) {
    return (
      <>
        <PageHeader title={t("customer.cartTitle")} eyebrow={t("customer.cartEyebrow")} />
        <ErrorState error={cartQuery.error} onRetry={() => void cartQuery.refetch()} />
      </>
    )
  }

  const total = items.reduce((sum, item) => sum + item.price * item.quantity, 0)
  const currency = items[0]?.currency ?? ""
  const count = items.reduce((s, i) => s + i.quantity, 0)

  return (
    <div>
      <PageHeader
        title={t("customer.cartTitle")}
        eyebrow={`${t("customer.cartEyebrow")} · ${count}`}
        description={t("cart.desc")}
        actions={
          items.length > 0 ? (
            <Button variant="outline" size="sm" disabled={clearMutation.isPending} onClick={() => clearMutation.mutate()}>
              <Trash2 /> {t("cart.empty")}
            </Button>
          ) : undefined
        }
      />

      {items.length === 0 ? (
        <EmptyState
          title={t("cart.emptyTitle")}
          description={t("cart.emptyDesc")}
          actionLabel={t("customer.cartBrowseBtn")}
          actionTo="/events"
          icon={<ShoppingBag className="size-5" />}
        />
      ) : (
        <div className="grid gap-8 lg:grid-cols-[minmax(0,1fr)_23rem] lg:gap-12">
          <ul className="min-w-0 space-y-4">
            {items.map((item, i) => {
              const info = lookup(item.ticketTypeId)
              const event = info.event
              const parts = event ? dateParts(event.startAtUtc) : null

              return (
                <li key={item.ticketTypeId} className="ticket-edge animate-rise grid grid-cols-[5.5rem_1fr] overflow-hidden bg-card sm:grid-cols-[8rem_1fr_auto]" style={{ animationDelay: `${i * 60}ms` }}>
                  {event ? (
                    <Link to={`/events/${event.id}`} className="block">
                      <EventPoster event={event} size="sm" showTitle={false} showMeta={false} className="h-full min-h-28" />
                    </Link>
                  ) : (
                    <Skeleton className="h-full min-h-28 rounded-none" />
                  )}
                  <div className="min-w-0 p-4 sm:p-5">
                    <p className="label-micro">{parts ? `${parts.weekday} ${parts.day} ${parts.month} · ${parts.time}` : t("common.loading")}</p>
                    <div className="mt-1 truncate font-display text-xl font-extrabold tracking-tight">{event?.title ?? <Skeleton className="h-6 w-48" />}</div>
                    <p className="truncate text-sm text-muted-foreground">
                      {info.name}
                      {event && ` · ${venueOf(event.location)}`}
                    </p>
                    <p className="mt-2 font-mono text-xs text-muted-foreground tabular-nums">
                      {item.quantity} × {formatMoney(item.price, item.currency)}
                    </p>
                    {event && item.price > 0 && (
                      <p className="mt-1 text-xs text-muted-foreground">
                        <RefundPromise event={event} />
                      </p>
                    )}
                  </div>
                  <div className="col-span-2 flex items-center justify-between gap-3 border-t-2 border-dashed border-border px-4 py-3 sm:col-span-1 sm:flex-col sm:items-end sm:justify-center sm:border-t-0 sm:border-l-2 sm:px-6">
                    <p className="font-display text-2xl font-extrabold tracking-tight tabular-nums">{formatMoney(item.price * item.quantity, item.currency)}</p>
                    <Button
                      variant="ghost"
                      size="sm"
                      aria-label={t("cart.removeItem", { name: info.name })}
                      className="text-muted-foreground hover:text-destructive"
                      disabled={removeMutation.isPending}
                      onClick={() => removeMutation.mutate(item.ticketTypeId)}
                    >
                      <Trash2 /> {t("cart.remove")}
                    </Button>
                  </div>
                </li>
              )
            })}
            <li className="grid gap-3 pt-2 sm:grid-cols-2">
              <p className="flex items-center gap-3 rounded-md border-2 border-border px-4 py-3 text-sm">
                <Timer className="size-4 shrink-0 text-flare" /> {t("cart.holdHint")}
              </p>
              <p className="flex items-center gap-3 rounded-md border-2 border-border px-4 py-3 text-sm">
                <ShieldCheck className="size-4 shrink-0 text-flare" /> {t("cart.refundHint")}
              </p>
            </li>
          </ul>

          <aside className="h-fit rounded-lg border-2 border-border-strong bg-card shadow-hard lg:sticky lg:top-24">
            <div className="border-b-2 border-border-strong p-5">
              <p className="font-display text-2xl font-extrabold tracking-tight uppercase">{t("cart.summary")}</p>
            </div>
            <div className="space-y-4 p-5">
              <div>
                <label htmlFor="promo" className="label-micro mb-2 flex items-center gap-1.5">
                  <Tag className="size-3" /> {t("cart.promo")}
                </label>
                <Input
                  id="promo"
                  value={promoCode}
                  onChange={(e) => setPromoCode(e.target.value.toUpperCase().replace(/[^A-Z0-9_-]/g, ""))}
                  placeholder="SUMMER10"
                  maxLength={32}
                  className="font-mono tracking-[0.2em] uppercase"
                />
                <p className="mt-1.5 text-xs text-muted-foreground">{t("cart.promoHint")}</p>
              </div>
              <div className="perforation" />
              <SummaryRow label={t("cart.tickets", { count })} value={formatMoney(total, currency)} />
              <SummaryRow label={t("cart.fee")} value={formatMoney(0, currency)} />
              <SummaryRow label={t("cart.total")} value={formatMoney(total, currency)} strong />
              <Button variant="volt" size="xl" className="w-full" disabled={checkoutMutation.isPending} onClick={() => checkoutMutation.mutate()}>
                {checkoutMutation.isPending ? t("cart.reserving") : (
                  <>
                    {t("cart.checkout")} <ArrowRight />
                  </>
                )}
              </Button>
            </div>
          </aside>
        </div>
      )}
    </div>
  )
}
