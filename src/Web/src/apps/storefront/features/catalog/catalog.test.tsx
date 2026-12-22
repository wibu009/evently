import { render, screen } from "@testing-library/react"
import { MemoryRouter } from "react-router"
import { describe, expect, it } from "vitest"

import { browseQueryString } from "./api"
import { EventCard } from "./event-card"
import { eventThemeStyle } from "@/shared/events"
import { toSummary, type EventCardData, type EventDetail } from "@/shared/events"

const card = (patch: Partial<EventCardData> = {}): EventCardData => ({
  id: "0193e4a2-0000-7000-8000-000000000001",
  title: "Neon Nights",
  tagline: null,
  startAtUtc: "2030-06-01T20:00:00Z",
  endAtUtc: null,
  venue: "Warehouse 9, Lisbon",
  coverUrl: null,
  accentColor: null,
  categoryName: "Club",
  organizerName: "Midnight Sound",
  organizerSlug: "midnight-sound",
  organizerVerified: true,
  fromPrice: 20,
  currency: "USD",
  compareAtPrice: null,
  capacity: 100,
  ticketsSold: 10,
  ticketsSoldThisWeek: 2,
  publishedAtUtc: "2030-01-01T00:00:00Z",
  soldOut: false,
  sellingFast: false,
  ...patch
})

function renderCard(data: EventCardData) {
  return render(
    <MemoryRouter>
      <EventCard event={data} />
    </MemoryRouter>
  )
}

describe("EventCard", () => {
  it("shows the price, organizer and verified badge", () => {
    renderCard(card())
    expect(screen.getByText(/from/)).toHaveTextContent("$20")
    expect(screen.getByText("Midnight Sound")).toBeInTheDocument()
    expect(screen.getByLabelText("Verified organizer")).toBeInTheDocument()
  })

  it("puts the most useful fact on the sticker: sold out beats going fast beats a deal", () => {
    const { rerender } = renderCard(card({ soldOut: true, sellingFast: true, compareAtPrice: 40 }))
    expect(screen.getByText("Sold out")).toBeInTheDocument()

    rerender(
      <MemoryRouter>
        <EventCard event={card({ sellingFast: true, compareAtPrice: 40 })} />
      </MemoryRouter>
    )
    expect(screen.getByText("Going fast")).toBeInTheDocument()

    rerender(
      <MemoryRouter>
        <EventCard event={card({ compareAtPrice: 40 })} />
      </MemoryRouter>
    )
    expect(screen.getByText("−50%")).toBeInTheDocument()
  })

  it("says Free for free events", () => {
    renderCard(card({ fromPrice: 0 }))
    expect(screen.getByText("Free")).toBeInTheDocument()
  })
})

describe("catalog helpers", () => {
  it("maps a card to the poster summary", () => {
    expect(toSummary(card({ coverUrl: "https://x/y.jpg" }))).toMatchObject({ location: "Warehouse 9, Lisbon", coverImageUrl: "https://x/y.jpg" })
  })

  it("builds browse queries with only the filters that are set (cursor included)", () => {
    expect(browseQueryString({ search: "jazz", deals: true, cursor: "abc" })).toBe("search=jazz&deals=true&cursor=abc&limit=24")
    expect(browseQueryString({})).toBe("limit=24")
  })

  it("scopes the organizer palette to CSS variables only when a full palette is set", () => {
    const base = { typeface: "Condensed", backgroundColor: null, foregroundColor: null, accentColor: null } as unknown as EventDetail
    expect(eventThemeStyle(base)).not.toHaveProperty("--background")
    expect(eventThemeStyle(base)).toHaveProperty("--font-display")

    const painted = eventThemeStyle({ ...base, backgroundColor: "#121210", foregroundColor: "#f4efe4" }, "dark")
    expect(painted).toHaveProperty("--background", "#121210")
    expect(painted).toHaveProperty("--foreground", "#F4EFE4")
    expect(painted).toHaveProperty("--border-strong")
  })
})
