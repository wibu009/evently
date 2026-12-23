import { useState } from "react"
import { keepPreviousData, useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { Ban, Plus } from "lucide-react"
import { toast } from "sonner"

import { EmptyState, ErrorState, LoadingState, PageHeader, PaginationControls, StatusBadge } from "@/shared/components/states"
import { useI18n } from "@/shared/i18n"
import { CURRENCIES, currencyLabel, currencyStep } from "@/shared/lib/currencies"
import { formatDateTime, formatMoney } from "@/shared/lib/format"
import { errorMessage } from "@/shared/lib/http"
import { Button } from "@/shared/ui/button"
import { Input } from "@/shared/ui/input"
import { Label } from "@/shared/ui/label"
import { promoCodesApi } from "../../shared/api"
import { useCurrentOrg } from "../../shared/org-context"
import { useSalesAllowance } from "../../shared/sales-plan"
import type { PromoCode as PromoCodeResponse } from "../../shared/types"

const PAGE_SIZE = 20

interface Draft {
  code: string
  kind: "Percentage" | "FixedAmount"
  value: string
  /** Null until the organizer picks one: the currency they usually sell in. */
  currency: string | null
  maxRedemptions: string
  validUntil: string
}

const emptyDraft: Draft = { code: "", kind: "Percentage", value: "10", currency: null, maxRedemptions: "", validUntil: "" }

function discountOf(promo: PromoCodeResponse) {
  return promo.discountType === "Percentage" ? `${promo.discountValue}%` : formatMoney(promo.discountValue, promo.currency)
}

function statusOf(promo: PromoCodeResponse) {
  if (promo.validUntilUtc && new Date(promo.validUntilUtc).getTime() < Date.now()) return "Expired"
  if (promo.maxRedemptions !== null && promo.timesRedeemed >= promo.maxRedemptions) return "Exhausted"
  return "Active"
}

export function PromoCodesPage() {
  const queryClient = useQueryClient()
  const org = useCurrentOrg()
  const [page, setPage] = useState(1)
  const [draft, setDraft] = useState<Draft>(emptyDraft)
  const { t } = useI18n()
  const usualCurrency = useSalesAllowance(org.id).data?.currency ?? CURRENCIES[0].code
  const currency = draft.currency ?? usualCurrency

  const promoQuery = useQuery({
    queryKey: ["promo-codes", org.id, page],
    queryFn: ({ signal }) => promoCodesApi.list(org.id, page, PAGE_SIZE, signal),
    placeholderData: keepPreviousData
  })

  const refresh = () => void queryClient.invalidateQueries({ queryKey: ["promo-codes"] })

  const value = Number(draft.value)
  const valid =
    /^[A-Z0-9_-]{3,32}$/.test(draft.code) &&
    Number.isFinite(value) &&
    value > 0 &&
    (draft.kind === "FixedAmount" || value <= 100) &&
    (draft.maxRedemptions === "" || Number(draft.maxRedemptions) >= 1)

  const create = useMutation({
    mutationFn: () =>
      promoCodesApi.create(org.id, {
        code: draft.code,
        discountType: draft.kind === "Percentage" ? 0 : 1,
        discountValue: value,
        currency,
        maxRedemptions: draft.maxRedemptions ? Number(draft.maxRedemptions) : null,
        validFromUtc: new Date().toISOString(),
        validUntilUtc: draft.validUntil ? new Date(draft.validUntil).toISOString() : null
      }),
    onSuccess: () => {
      toast.success(t("studio.promo.created", { code: draft.code }))
      setDraft(emptyDraft)
      refresh()
    },
    onError: (error) => toast.error(errorMessage(error))
  })

  const deactivate = useMutation({
    mutationFn: promoCodesApi.deactivate,
    onSuccess: () => {
      toast.info(t("studio.promo.deactivated"))
      refresh()
    },
    onError: (error) => toast.error(errorMessage(error))
  })

  return (
    <div>
      <PageHeader eyebrow={org.name} title={t("studio.promo.title")} description={t("studio.promo.description")} />

      {(
        <form
          className="mb-10 grid gap-4 rounded-lg border-2 border-border-strong bg-card p-5 md:grid-cols-6"
          onSubmit={(e) => {
            e.preventDefault()
            if (valid) create.mutate()
          }}
        >
          <div className="space-y-2 md:col-span-2">
            <Label htmlFor="code">{t("studio.promo.code")}</Label>
            <Input
              id="code"
              value={draft.code}
              placeholder="EARLYBIRD"
              className="font-mono tracking-widest uppercase"
              onChange={(e) => setDraft({ ...draft, code: e.target.value.toUpperCase().replace(/[^A-Z0-9_-]/g, "").slice(0, 32) })}
            />
          </div>
          <div className="space-y-2">
            <Label htmlFor="kind">{t("studio.promo.type")}</Label>
            <select
              id="kind"
              value={draft.kind}
              onChange={(e) => setDraft({ ...draft, kind: e.target.value as Draft["kind"] })}
              className="h-10 w-full rounded-md border-2 border-input bg-card px-2 text-sm"
            >
              <option value="Percentage">{t("studio.promo.percent")}</option>
              <option value="FixedAmount">{t("studio.promo.fixed")}</option>
            </select>
          </div>
          <div className="space-y-2">
            <Label htmlFor="value">{draft.kind === "Percentage" ? t("studio.promo.percent") : t("studio.promo.amount", { currency })}</Label>
            <Input id="value" type="number" min={draft.kind === "Percentage" ? "0.01" : currencyStep(currency)} step={draft.kind === "Percentage" ? "0.01" : currencyStep(currency)} value={draft.value} onChange={(e) => setDraft({ ...draft, value: e.target.value })} />
            {draft.kind === "FixedAmount" && (
              <select
                aria-label={t("studio.currency.label")}
                value={currency}
                onChange={(e) => setDraft({ ...draft, currency: e.target.value })}
                className="h-10 w-full rounded-md border-2 border-input bg-card px-2 text-sm"
              >
                {CURRENCIES.map((c) => (
                  <option key={c.code} value={c.code}>
                    {currencyLabel(c.code)}
                  </option>
                ))}
              </select>
            )}
          </div>
          <div className="space-y-2">
            <Label htmlFor="max">{t("studio.promo.maxUses")}</Label>
            <Input id="max" type="number" min="1" placeholder="∞" value={draft.maxRedemptions} onChange={(e) => setDraft({ ...draft, maxRedemptions: e.target.value })} />
          </div>
          <div className="space-y-2">
            <Label htmlFor="until">{t("studio.promo.validUntil")}</Label>
            <Input id="until" type="datetime-local" value={draft.validUntil} onChange={(e) => setDraft({ ...draft, validUntil: e.target.value })} />
          </div>
          <p className="text-xs text-muted-foreground md:col-span-6">
            {t(draft.kind === "Percentage" ? "studio.currency.promoPercent" : "studio.currency.promoFixed", { currency })}
          </p>
          <div className="md:col-span-6">
            <Button type="submit" disabled={!valid || create.isPending}>
              <Plus /> {t("studio.promo.create")}
            </Button>
          </div>
        </form>
      )}

      {promoQuery.isPending ? (
        <LoadingState />
      ) : promoQuery.isError ? (
        <ErrorState error={promoQuery.error} onRetry={() => void promoQuery.refetch()} />
      ) : promoQuery.data.promoCodes.length === 0 ? (
        <EmptyState title={t("studio.promo.none")} description={t("studio.promo.noneDesc")} />
      ) : (
        <>
          <div className="overflow-x-auto rounded-lg border-2 border-border-strong">
            <table className="w-full min-w-[44rem] text-sm">
              <thead className="border-b-2 border-border-strong bg-secondary/60 text-left">
                <tr className="font-mono text-[10px] tracking-[0.16em] uppercase">
                  <th className="px-4 py-3">{t("studio.promo.code")}</th>
                  <th className="px-4 py-3">{t("studio.promo.discount")}</th>
                  <th className="px-4 py-3">{t("studio.promo.used")}</th>
                  <th className="px-4 py-3">{t("studio.promo.validUntil")}</th>
                  <th className="px-4 py-3">{t("studio.sales.status")}</th>
                  <th className="sticky right-0 bg-secondary px-4 py-3 md:static md:bg-transparent" />
                </tr>
              </thead>
              <tbody>
                {promoQuery.data.promoCodes.map((promo) => {
                  const status = statusOf(promo)
                  return (
                    <tr key={promo.id} className="border-b border-border last:border-b-0">
                      <td className="px-4 py-3 font-mono font-bold tracking-wider">{promo.code}</td>
                      <td className="px-4 py-3">{t("studio.promo.off", { amount: discountOf(promo) })}</td>
                      <td className="px-4 py-3 font-mono tabular-nums">
                        {promo.timesRedeemed}
                        {promo.maxRedemptions !== null && ` / ${promo.maxRedemptions}`}
                      </td>
                      <td className="px-4 py-3 text-muted-foreground">{promo.validUntilUtc ? formatDateTime(promo.validUntilUtc) : t("studio.promo.noEnd")}</td>
                      <td className="px-4 py-3">
                        <StatusBadge status={status} />
                      </td>
                      <td className="sticky right-0 bg-card shadow-[-8px_0_8px_-8px_rgba(0,0,0,0.5)] md:static md:shadow-none px-4 py-3 text-right">
                        {status === "Active" && (
                          <Button
                            variant="ghost"
                            size="sm"
                            disabled={deactivate.isPending}
                            onClick={() => {
                              if (window.confirm(t("studio.promo.confirm", { code: promo.code }))) deactivate.mutate(promo.id)
                            }}
                          >
                            <Ban /> {t("studio.promo.deactivate")}
                          </Button>
                        )}
                      </td>
                    </tr>
                  )
                })}
              </tbody>
            </table>
          </div>
          <PaginationControls page={page} pageSize={PAGE_SIZE} totalCount={promoQuery.data.totalCount} onPageChange={setPage} />
        </>
      )}
    </div>
  )
}
