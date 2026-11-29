/**
 * The seller agreement shown to organizers. The version MUST match `SellerAgreement.CurrentVersion` on the server:
 * acceptance is recorded against it, and a new version makes every seller accept again before selling paid tickets.
 *
 * DRAFT: written to describe the marketplace model the product implements. Have it reviewed by counsel (Vietnam and
 * the main seller countries) before launch.
 */
export const SELLER_AGREEMENT_VERSION = "2026-11-29"

export const SELLER_AGREEMENT: { title: string; body: string }[] = [
  {
    title: "You are the seller",
    body: "Tickets are sold by you, the organizer, to fans. Evently runs the marketplace and collects payment on your behalf; it is not the seller, promoter or organizer of your events. Receipts are issued in your legal name."
  },
  {
    title: "Your taxes and paperwork",
    body: "You declare and pay the taxes due on your ticket sales in every country where they arise, and you issue any invoices your local law requires. Where the law obliges Evently to withhold tax on your behalf (for example for individual sellers in Vietnam), Evently withholds it, files it and gives you a statement of what was withheld."
  },
  {
    title: "Your event, your responsibility",
    body: "Licences, permits, venue agreements, insurance, safety, age limits and accessibility are yours to arrange. You describe the event truthfully, including what each ticket tier and perk includes."
  },
  {
    title: "Accurate legal details",
    body: "The legal name, country, tax number and address you enter are true and kept up to date. Evently may verify them and may pause sales or payouts while they are missing, unverifiable or false."
  },
  {
    title: "Refunds and disputes",
    body: "You honour refunds under your stated policy and the consumer law that applies. Cancelled events are refunded to fans automatically. Chargebacks and disputes on your sales are your liability; Evently returns its fee pro rata on refunds."
  },
  {
    title: "Evently's fee",
    body: "Evently charges the published platform fee on paid tickets and invoices you for it. Your statements show every sale, refund and fee line."
  },
  {
    title: "Prohibited events and sanctions",
    body: "No unlawful events. You are not a sanctioned person and do not sell to sanctioned destinations. Evently may remove listings and suspend organizations that break these terms."
  },
  {
    title: "Records",
    body: "Evently keeps transaction records for as long as the law requires (at least 10 years for accounting records in Vietnam) and gives you statements and exports of your sales."
  }
]
