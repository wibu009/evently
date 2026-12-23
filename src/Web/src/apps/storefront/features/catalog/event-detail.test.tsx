import { cleanup, render, screen } from "@testing-library/react"
import { QueryClient, QueryClientProvider } from "@tanstack/react-query"
import { renderToStaticMarkup } from "react-dom/server"
import { MemoryRouter, Route, Routes } from "react-router"
import { afterEach, describe, expect, it, vi } from "vitest"

import { ThemeProvider } from "@/shared/theme"
import type { EventDetail } from "@/shared/events"

const id = "0193e4a2-0000-7000-8000-000000000030"
const layouts = ["Poster", "Cinematic", "Editorial", "Split", "Classical", "Gallery", "Brutalist", "Stage"]

vi.mock("@/shared/auth", async (importOriginal) => ({
  ...(await importOriginal<typeof import("@/shared/auth")>()),
  useAuthContext: () => ({ isAuthenticated: false, user: null }),
  useSignInPrompt: () => vi.fn()
}))

const { EventDetailPage } = await import("./pages/event-detail.page")

afterEach(cleanup)

function hero(layout: string, title: string) {
  const event = {
    id, organizationId: id, organizerName: "Deck", organizerSlug: "deck", categoryId: id,
    title, description: "Slow house.", location: "District 4, Saigon",
    startAtUtc: "2030-06-01T20:00:00Z", endAtUtc: null, status: "Published",
    venueName: null, latitude: null, longitude: null, venueMapUrl: null,
    images: [{ id, imageUrl: "https://images.unsplash.com/photo-1", isCover: true, kind: "Image" }],
    ticketTypes: [], contentBlocks: [],
    layout, typeface: "Kinetic", texture: "Aurora", surfaceStyle: "Glass", cornerStyle: "Rounded",
    ornamentStyle: "None", headlineStyle: "TitleCase"
  } as unknown as EventDetail
  const client = new QueryClient({ defaultOptions: { queries: { retry: false, staleTime: Infinity } } })
  client.setQueryData(["event", id], event)

  return (
    <QueryClientProvider client={client}>
      <ThemeProvider defaultTheme="light">
        <MemoryRouter initialEntries={[`/events/${id}`]}>
          <Routes>
            <Route path="/events/:eventId" element={<EventDetailPage />} />
          </Routes>
        </MemoryRouter>
      </ThemeProvider>
    </QueryClientProvider>
  )
}

describe("EventDetailPage hero", () => {
  it.each(layouts)("prints the title once, never again on top of the photo (%s)", (layout) => {
    render(hero(layout, "Rooftop Gradient"))

    expect(screen.getAllByText("Rooftop Gradient")).toHaveLength(1)
  })

  it.each(layouts)("shrinks a long word to its column instead of breaking it (%s)", (layout) => {
    // Read the style from the markup React writes: jsdom's CSS parser drops min() from font-size, browsers keep it.
    const markup = renderToStaticMarkup(hero(layout, "Street Photography Lab"))
    const page = new DOMParser().parseFromString(markup, "text/html")
    const title = [...page.querySelectorAll("h1 [style]")].find((node) => node.textContent === "Street Photography Lab")

    expect(title?.getAttribute("style")).toMatch(/font-size:\s*min\(1em, calc\(100cqi \/ [\d.]+\)\)/)
  })
})
