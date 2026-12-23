import { useState } from "react"
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { toast } from "sonner"
import { BadgeCheck, Sprout, TrendingUp } from "lucide-react"

import { useI18n, type TranslationKey } from "@/shared/i18n"
import { Button } from "@/shared/ui/button"
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle, DialogTrigger } from "@/shared/ui/dialog"
import { Label } from "@/shared/ui/label"
import { Textarea } from "@/shared/ui/textarea"
import { errorMessage } from "@/shared/lib/http"
import { formatDay, formatMoney } from "@/shared/lib/format"
import { salesPlanApi } from "./api"
import { useOrg } from "./org-context"
import type { SalesAllowance } from "./types"

const LEVEL_NAMES = {
  Starter: "studio.plan.Starter",
  Established: "studio.plan.Established",
  Verified: "studio.plan.Verified"
} as const satisfies Record<SalesAllowance["level"], TranslationKey>

export function useSalesAllowance(organizationId: string, eventId?: string, currency?: string) {
  return useQuery({
    queryKey: ["sales-allowance", organizationId, eventId ?? null, currency ?? null],
    queryFn: ({ signal }) => salesPlanApi.allowance(organizationId, { eventId, currency }, signal),
    staleTime: 30_000
  })
}

/**
 * The organization's plan as a progress card, not a wall: what it may sell today, how that grows on its own,
 * and (for owners) a one-click verification request.
 */
export function PlanCard({ organizationId, currency }: { organizationId: string; currency?: string }) {
  const { t } = useI18n()
  const allowance = useSalesAllowance(organizationId, undefined, currency)
  const { can } = useOrg()

  if (!allowance.data) return null
  const plan = allowance.data

  if (plan.unlimited) {
    return (
      <div className="flex items-start gap-3 rounded-lg border-2 border-border-strong bg-card p-5">
        <BadgeCheck className="mt-0.5 size-5 shrink-0 text-sky" />
        <div>
          <p className="font-display text-lg font-extrabold">{t(LEVEL_NAMES.Verified)}</p>
          <p className="text-sm text-muted-foreground">{t("studio.plan.unlimited")}</p>
        </div>
      </div>
    )
  }

  return (
    <div className="rounded-lg border-2 border-border-strong bg-card p-5">
      <div className="flex flex-wrap items-start justify-between gap-3">
        <div className="flex items-start gap-3">
          {plan.level === "Starter" ? <Sprout className="mt-0.5 size-5 shrink-0 text-volt" /> : <TrendingUp className="mt-0.5 size-5 shrink-0 text-volt" />}
          <div>
            <p className="font-display text-lg font-extrabold">{t(LEVEL_NAMES[plan.level])}</p>
            <ul className="mt-1 space-y-0.5 text-sm text-muted-foreground">
              <li>
                {t("studio.plan.maxEvents", { max: plan.maxLiveEvents ?? 0, now: plan.liveEvents })}
              </li>
              <li>
                {t("studio.plan.maxValue", { amount: formatMoney(plan.maxPaidValuePerEvent ?? 0, plan.currency) })}
              </li>
            </ul>
          </div>
        </div>
        {can("ManageMembers") && <VerificationRequest organizationId={organizationId} requestedAtUtc={plan.verificationRequestedAtUtc} />}
      </div>
      {plan.level === "Starter" && plan.nextLevelMaxPaidValuePerEvent != null && (
        <p className="mt-4 rounded-md bg-muted/60 px-3 py-2 text-sm">
          {t(plan.completedPaidEventsToNextLevel === 1 ? "studio.plan.growsFirst" : "studio.plan.growsMore", {
            count: plan.completedPaidEventsToNextLevel ?? 0,
            amount: formatMoney(plan.nextLevelMaxPaidValuePerEvent, plan.currency)
          })}
        </p>
      )}
    </div>
  )
}

function VerificationRequest({ organizationId, requestedAtUtc }: { organizationId: string; requestedAtUtc: string | null }) {
  const { t } = useI18n()
  const [open, setOpen] = useState(false)
  const [note, setNote] = useState("")
  const queryClient = useQueryClient()
  const request = useMutation({
    mutationFn: () => salesPlanApi.requestVerification(organizationId, note.trim() || null),
    onSuccess: () => {
      toast.success(t("studio.plan.requestSent"))
      setOpen(false)
      setNote("")
      void queryClient.invalidateQueries({ queryKey: ["sales-allowance", organizationId] })
    },
    onError: (error) => toast.error(errorMessage(error))
  })

  if (requestedAtUtc) {
    return (
      <p className="max-w-56 text-right text-xs text-muted-foreground">
        {t("studio.plan.requestedOn", { date: formatDay(requestedAtUtc) })}
      </p>
    )
  }

  return (
    <Dialog open={open} onOpenChange={setOpen}>
      <DialogTrigger asChild>
        <Button variant="outline" size="sm">
          <BadgeCheck /> {t("studio.plan.getVerified")}
        </Button>
      </DialogTrigger>
      <DialogContent className="sm:max-w-md">
        <DialogHeader>
          <DialogTitle className="font-display text-2xl font-extrabold uppercase">{t("studio.plan.getVerified")}</DialogTitle>
          <DialogDescription>
            {t("studio.plan.getVerifiedDesc")}
          </DialogDescription>
        </DialogHeader>
        <div className="space-y-1.5">
          <Label htmlFor="verify-note">{t("studio.plan.about")}</Label>
          <Textarea
            id="verify-note"
            rows={4}
            maxLength={1000}
            value={note}
            onChange={(e) => setNote(e.target.value)}
            placeholder={t("studio.plan.aboutExample")}
          />
        </div>
        <DialogFooter>
          <Button variant="volt" disabled={request.isPending} onClick={() => request.mutate()}>
            {request.isPending ? t("studio.plan.sending") : t("studio.plan.send")}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  )
}

/**
 * Live counter under the "add tier" form: shows what is left before the organizer types anything, and suggests a
 * quantity that fits instead of letting the save fail.
 */
export function TierPlanHint({
  plan,
  price,
  quantity,
  currency,
  onUseQuantity
}: {
  plan: SalesAllowance | undefined
  price: number
  quantity: number
  currency: string
  onUseQuantity: (quantity: number) => void
}) {
  const { t } = useI18n()
  if (!plan || plan.unlimited || plan.remainingPaidValue == null) return null

  const sameCurrency = plan.currency === currency.toUpperCase()
  const value = price > 0 && quantity > 0 ? price * quantity : 0
  const fits = !sameCurrency || value <= plan.remainingPaidValue
  const fittingQuantity = price > 0 ? Math.floor(plan.remainingPaidValue / price) : 0

  return (
    <p className="mt-2 text-xs text-muted-foreground" aria-live="polite">
      {t("studio.plan.left", { plan: t(LEVEL_NAMES[plan.level]), amount: formatMoney(plan.remainingPaidValue, plan.currency) })}
      {!fits && (
        <>
          {" "}
          {t("studio.plan.worth", { amount: formatMoney(value, plan.currency) })}{" "}
          {fittingQuantity > 0 ? (
            <>
              <button type="button" className="font-semibold text-foreground underline underline-offset-2" onClick={() => onUseQuantity(fittingQuantity)}>
                {t("studio.plan.useQuantity", { count: fittingQuantity })}
              </button>{" "}
              {t("studio.plan.orVerify")}
            </>
          ) : (
            t("studio.plan.tooMuch")
          )}
        </>
      )}
    </p>
  )
}

/** True when the tier being added would go over the plan (the form waits instead of failing on save). */
export function exceedsPlan(plan: SalesAllowance | undefined, price: number, quantity: number, currency: string): boolean {
  if (!plan || plan.unlimited || plan.remainingPaidValue == null || plan.currency !== currency.toUpperCase()) return false
  return price > 0 && quantity > 0 && price * quantity > plan.remainingPaidValue
}
