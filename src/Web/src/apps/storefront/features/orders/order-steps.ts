import type { TranslateParams, TranslationKey } from "@/shared/i18n"
import type { OrderResponse } from "./types"

type Translate = (key: TranslationKey, params?: TranslateParams) => string

export type StepState = "done" | "active" | "failed" | "todo"

export interface Step {
  label: string
  detail: string
  state: StepState
}

/** The three customer-facing milestones, derived from the saga's state. */
export function stepsFor(order: OrderResponse, tickets: { issued: number; valid: number }, t: Translate): Step[] {
  const state = order.fulfillmentState ?? (order.status === "Pending" ? "AwaitingPayment" : order.status)
  const attempts = order.payment?.failedAttempts ?? 0

  const payment: Step = (() => {
    switch (state) {
      case "AwaitingPayment":
        return { label: t("orders.payment"), detail: attempts > 0 ? t("orders.declinedCount", { count: attempts }) : t("orders.waitingForYou"), state: "active" }
      case "Releasing":
        return { label: t("orders.payment"), detail: t("orders.closing"), state: "active" }
      case "Expired":
        return { label: t("status.Expired"), detail: t("orders.expiredHint"), state: "failed" }
      case "Canceled":
        return { label: t("status.Canceled"), detail: t("orders.canceledHint"), state: "failed" }
      default:
        return { label: t("status.Paid"), detail: t("orders.paidHint"), state: "done" }
    }
  })()

  const ticketStep: Step = (() => {
    switch (state) {
      case "Paid":
        return { label: t("orders.tickets"), detail: t("orders.issuing"), state: "active" }
      case "Fulfilled":
        // A canceled event voids tickets without changing the order: "0 ready to scan" would read like a fault.
        return {
          label: t("orders.tickets"),
          detail: tickets.issued > 0 && tickets.valid === 0 ? t("orders.noneValid") : t("orders.ready", { count: tickets.valid }),
          state: "done"
        }
      case "Refunding":
        return { label: t("orders.refunding"), detail: t("orders.refundingHint"), state: "active" }
      case "Refunded":
        return { label: t("status.Refunded"), detail: t("orders.refundedHint"), state: "failed" }
      default:
        return { label: t("orders.tickets"), detail: t("orders.afterPayment"), state: "todo" }
    }
  })()

  return [{ label: t("orders.reserved"), detail: t("orders.reservedHint"), state: "done" }, payment, ticketStep]
}
