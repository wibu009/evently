import { cleanup, render, screen } from "@testing-library/react"
import { MemoryRouter } from "react-router"
import { afterEach, describe, expect, it } from "vitest"

import { TicketPass } from "./ticket-pass"
import { formatDateTime } from "@/shared/lib/format"

const visibleFrom = "2030-05-01T18:00:00Z"

function show(code: string | null) {
  render(
    <MemoryRouter>
      <TicketPass code={code} codeVisibleFromUtc={visibleFrom} ticketTypeName="General" event={null} />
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

  it("shows the code once the server sends it", () => {
    show("tc_123")

    expect(screen.getByText("tc_123")).toBeInTheDocument()
  })
})
