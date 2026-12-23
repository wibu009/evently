import { cleanup, render, screen } from "@testing-library/react"
import { MemoryRouter } from "react-router"
import { afterEach, describe, expect, it } from "vitest"

import { TicketPass } from "./ticket-pass"
import { formatDateTime } from "@/shared/lib/format"

const visibleFrom = "2030-05-01T18:00:00Z"

function show(code: string | null, voided = false) {
  render(
    <MemoryRouter>
      <TicketPass code={code} codeVisibleFromUtc={visibleFrom} ticketTypeName="General" event={null} voided={voided} />
    </MemoryRouter>
  )
}

describe("TicketPass", () => {
  afterEach(cleanup)

  it("tells the holder when the QR appears while the server holds the code back", () => {
    show(null)

    expect(screen.getByText(`Your QR code appears on ${formatDateTime(visibleFrom)}`)).toBeInTheDocument()
    expect(screen.queryByText("Ticket code")).not.toBeInTheDocument()
  })

  it("promises no QR and shows no code on a ticket that was given back", () => {
    show(null, true)
    show("tc_123", true)

    expect(screen.getAllByText("This ticket is no longer valid")).toHaveLength(2)
    expect(screen.queryByText(/Your QR code appears/)).not.toBeInTheDocument()
    expect(screen.queryByText("tc_123")).not.toBeInTheDocument()
  })

  it("shows the code once the server sends it", () => {
    show("tc_123")

    expect(screen.getByText("tc_123")).toBeInTheDocument()
  })
})
