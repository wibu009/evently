import type { TranslationKey } from "@/shared/i18n"

/** From strict to generous. A published event may only move down this list. */
export const REFUND_POLICIES = ["None", "OnRequest", "ThirtyDays", "SevenDays", "OneDay"] as const
export type RefundPolicy = (typeof REFUND_POLICIES)[number]

const DAYS_BEFORE: Partial<Record<RefundPolicy, number>> = { ThirtyDays: 30, SevenDays: 7, OneDay: 1 }

function known(policy: string): RefundPolicy {
  // An unknown value must not promise anything the server may not keep.
  return REFUND_POLICIES.find((p) => p === policy) ?? "OnRequest"
}

/** What a buyer is told before paying. The server decides; this only words its rule. */
export function refundPromise(policy: string, startAtUtc: string, now = Date.now()): { key: TranslationKey; untilUtc?: string } {
  const value = known(policy)
  const days = DAYS_BEFORE[value]
  if (days === undefined) return { key: value === "None" ? "refunds.promise.none" : "refunds.promise.onRequest" }

  const until = new Date(startAtUtc).getTime() - days * 86_400_000
  return until > now ? { key: "refunds.promise.until", untilUtc: new Date(until).toISOString() } : { key: "refunds.promise.onRequest" }
}

/** The policies an event may still switch to. */
export function allowedPolicies(current: string, published: boolean): readonly RefundPolicy[] {
  return published ? REFUND_POLICIES.slice(REFUND_POLICIES.indexOf(known(current))) : REFUND_POLICIES
}
