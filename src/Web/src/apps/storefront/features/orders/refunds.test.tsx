import { cleanup, render, screen } from "@testing-library/react"
import userEvent from "@testing-library/user-event"
import { QueryClient, QueryClientProvider } from "@tanstack/react-query"
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest"

import { setActiveLocale } from "@/shared/i18n"
import { ordersApi } from "./api"
import { RefundDialog, RefundStatus } from "./refunds"
import type { OrderResponse, RefundOptions, RefundOptionTicket } from "./types"

const order = { id: "order-1", status: "Paid" } as OrderResponse

function ticket(id: string, decision: RefundOptionTicket["decision"], why: string | null = null): RefundOptionTicket {
  return { ticketId: id, ticketType: `Tier ${id}`, eventId: "e", eventTitle: "Show", amount: 20, policy: "SevenDays", decision, why, automaticUntilUtc: null }
}

function options(tickets: RefundOptionTicket[], more: Partial<RefundOptions> = {}): RefundOptions {
  return { currency: "USD", refundable: 60, blocked: null, tickets, history: [], sellerName: "Harbour Ltd", sellerContact: "hello@harbour.test", ...more }
}

const show = (ui: React.ReactNode) => render(<QueryClientProvider client={new QueryClient()}>{ui}</QueryClientProvider>)

beforeEach(() => setActiveLocale("en"))
afterEach(() => {
  cleanup()
  vi.restoreAllMocks()
})

describe("RefundDialog", () => {
  it("has everything returnable ticked, and sends only that", async () => {
    const refund = vi.spyOn(ordersApi, "refund").mockResolvedValue({ id: "r", status: "Processing", amount: 40, currency: "USD" })
    show(<RefundDialog order={order} options={options([ticket("a", "Automatic"), ticket("b", "Automatic"), ticket("c", "No", "OrderRefunds.TicketUsed")])} />)

    await userEvent.click(screen.getByRole("button", { name: "Give back tickets" }))
    expect(screen.getByText(/Already used at the door/)).toBeTruthy()
    await userEvent.click(screen.getByRole("button", { name: /Refund \$40\.00/ }))

    expect(refund).toHaveBeenCalledWith("order-1", ["a", "b"], undefined)
  })

  it("says that the organizer decides as soon as one chosen ticket needs an answer", async () => {
    show(<RefundDialog order={order} options={options([ticket("a", "Automatic"), ticket("b", "OnRequest")])} />)

    await userEvent.click(screen.getByRole("button", { name: "Give back tickets" }))
    expect(screen.getByRole("button", { name: /Ask for \$40\.00/ })).toBeTruthy()

    await userEvent.click(screen.getByRole("checkbox", { name: /Tier b/ }))
    expect(screen.getByRole("button", { name: /Refund \$20\.00/ })).toBeTruthy()
  })

  it("never promises more than what is left of the order", async () => {
    show(<RefundDialog order={order} options={options([ticket("a", "Automatic"), ticket("b", "Automatic")], { refundable: 35 })} />)

    await userEvent.click(screen.getByRole("button", { name: "Give back tickets" }))
    expect(screen.getByRole("button", { name: /Refund \$35\.00/ })).toBeTruthy()
    expect(screen.getByText(/Part of this order was already refunded/)).toBeTruthy()

    await userEvent.click(screen.getByRole("checkbox", { name: /Tier b/ }))
    expect(screen.getByRole("button", { name: /Refund \$20\.00/ })).toBeTruthy()
    expect(screen.queryByText(/Part of this order was already refunded/)).toBeNull()
  })

  it("offers nothing while a refund is blocked or impossible", () => {
    show(<RefundDialog order={order} options={options([ticket("a", "Automatic")], { blocked: "OrderRefunds.DisputeOpen" })} />)
    show(<RefundDialog order={order} options={options([ticket("a", "No", "OrderRefunds.NoRefunds")])} />)

    expect(screen.queryByRole("button")).toBeNull()
  })
})

describe("RefundStatus", () => {
  it("names who owes the money when the gateway could not send it", () => {
    const owed = { id: "r", origin: "Buyer", status: "SellerMustPay", amount: 20, currency: "USD", tickets: 1, reason: null, note: null, createdAtUtc: "2030-01-01T00:00:00Z", completedAtUtc: null }
    show(<RefundStatus options={options([], { history: [owed] })} />)

    expect(screen.getByText(/Harbour Ltd pays you directly.*hello@harbour\.test/)).toBeTruthy()
  })
})
