import type { TranslateParams, TranslationKey } from "@/shared/i18n"

/** What the server writes to the audit logs the activity page reads (command names, and staff actions). */
const ACTIONS = [
  "AddEventImage",
  "CancelEvent",
  "ChangeEventCurrency",
  "ChangeRefundPolicy",
  "CompleteEvent",
  "CreateEvent",
  "CreateTicketType",
  "PublishEvent",
  "RemoveEventImage",
  "RescheduleEvent",
  "SetCoverImage",
  "UpdateEventAppearance",
  "UpdateEvent",
  "UpdateEventContentBlocks",
  "UpdateEventVenue",
  "UpdateTicketTypeDesign",
  "UpdateTicketTypeDetails",
  "UpdateTicketTypePrice",
  "AcceptSellerAgreement",
  "CancelOwnerExit",
  "ChangeMemberRole",
  "InviteMember",
  "RemoveMember",
  "RequestVerification",
  "UpdateOrganizationAppearance",
  "UpdateOrganization",
  "UpdateSellerProfile",
  "ApproveRefundRequest",
  "DeclineRefundRequest",
  "RefundTickets",
  "RevealBuyerEmail",
  "CreatePromoCode",
  "DeactivatePromoCode",
  "RecordFeeSettlement",
  "TopUpFeeCredits",
  "VerifyOrganization",
  "SuspendOrganization",
  "ReinstateOrganization",
  "TakedownEvent",
  "DismissReport",
  "ClearEventFlag"
] as const

type Action = (typeof ACTIONS)[number]
type Translate = (key: TranslationKey, params?: TranslateParams) => string

const isKnown = (name: string): name is Action => (ACTIONS as readonly string[]).includes(name)

/** Evently's own staff act through the Console; the server marks those entries with a prefix. */
export const isStaffAction = (action: string) => /^(Platform|Console)\./.test(action)

/** "PublishEvent" → "Published an event". An action without a text yet keeps its name, split into words. */
export function describeAction(action: string, t: Translate): string {
  const name = action.replace(/^\w+\./, "")
  const text = isKnown(name) ? t(`studio.activity.action.${name}`) : name.replace(/([a-z])([A-Z])/g, "$1 $2")
  return isStaffAction(action) ? `${t("studio.activity.staff")}: ${text}` : text
}
