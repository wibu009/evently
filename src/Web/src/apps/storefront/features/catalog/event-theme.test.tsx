import { render, screen } from "@testing-library/react"
import { QueryClient, QueryClientProvider } from "@tanstack/react-query"
import { MemoryRouter, Route, Routes } from "react-router"
import { describe, expect, it, vi } from "vitest"

import { ThemeProvider } from "@/shared/theme"
import { pageThemeStyle, OrnamentCorners, OrnamentDivider, TextureOverlay } from "@/shared/events"
import type { EventDetail, OrganizerProfile } from "@/shared/events"

const mockOrganizer = vi.hoisted<OrganizerProfile>(() => ({
  id: "0193e4a2-0000-7000-8000-000000000010",
  name: "Grand Opera House",
  slug: "grand-opera",
  description: "Classical concerts and evening galas.",
  verified: true,
  upcomingEvents: 1,
  ticketsSold: 420,
  layout: "Classical",
  typeface: "Imperial",
  texture: "ArtDeco",
  surfaceStyle: "Classic",
  cornerStyle: "Arch",
  ornamentStyle: "Filigree",
  headlineStyle: "TitleCase",
  eventListStyle: "Editorial",
  accentColor: "#9A6B1E",
  backgroundColor: "#FAF5E8",
  foregroundColor: "#1D1610",
  darkAccentColor: "#E5BA64",
  darkBackgroundColor: "#120D0A",
  darkForegroundColor: "#F6EFE0",
  tagline: "Season 2026 in the main hall.",
  heroBannerUrl: "javascript:alert(1)",
  logoUrl: "data:text/html,<script>alert(1)</script>",
  websiteUrl: "javascript:alert(1)",
  location: "Vienna, Austria"
}))

vi.mock("./api", async (importOriginal) => {
  const actual = await importOriginal<typeof import("./api")>()
  return {
    ...actual,
    eventsApi: {
      ...actual.eventsApi,
      organizer: vi.fn().mockResolvedValue(mockOrganizer),
      browse: vi.fn().mockResolvedValue({ items: [], nextCursor: null })
    }
  }
})

const { EventPoster } = await import("@/shared/brand/poster")
const { OrganizerPage } = await import("./pages/organizer.page")

describe("pageThemeStyle security & dual-mode resolution", () => {
  it("ignores CSS injection attempts in color fields", () => {
    const poisoned = {
      typeface: "Imperial",
      cornerStyle: "Sharp",
      accentColor: "#9A6B1E; background-image: url(evil)",
      backgroundColor: "red",
      foregroundColor: "#000000",
      darkAccentColor: null,
      darkBackgroundColor: "#120D0A",
      darkForegroundColor: "#F6EFE0"
    } as unknown as EventDetail

    const light = pageThemeStyle(poisoned, "light") as Record<string, string>
    expect(light["--event-accent"]).toBeUndefined()
    // Falls back to synthesized light palette from valid dark pair, ignoring poisoned light values.
    expect(light["--background"]).toMatch(/^#[0-9A-F]{6}$/)
  })

  it("renders OrnamentCorners, OrnamentDivider, and TextureOverlay cleanly", () => {
    const { container } = render(
      <div className="relative">
        <TextureOverlay texture="ArtDeco" />
        <OrnamentCorners ornament="Filigree" />
        <OrnamentDivider ornament="Botanical" />
      </div>
    )
    expect(container.querySelectorAll("svg").length).toBeGreaterThanOrEqual(5)
  })
})

describe("OrganizerPage", () => {
  it("renders customized classical organization landing page and strips unsafe URLs", async () => {
    const qc = new QueryClient({ defaultOptions: { queries: { retry: false } } })
    render(
      <QueryClientProvider client={qc}>
        <ThemeProvider defaultTheme="light">
          <MemoryRouter initialEntries={["/o/grand-opera"]}>
            <Routes>
              <Route path="/o/:slug" element={<OrganizerPage />} />
            </Routes>
          </MemoryRouter>
        </ThemeProvider>
      </QueryClientProvider>
    )

    expect(await screen.findByRole("heading", { name: "Grand Opera House" })).toBeInTheDocument()
    expect(screen.getByText("Season 2026 in the main hall.")).toBeInTheDocument()
    expect(screen.getByText("Vienna, Austria")).toBeInTheDocument()
    // Unsafe javascript: and data: URLs must never render as links or images.
    expect(screen.queryByRole("link", { name: /website/i })).not.toBeInTheDocument()
    expect(document.querySelector("img[src^='javascript:'], img[src^='data:']")).toBeNull()
  })
})

describe("EventPoster security", () => {
  it("strips unsafe coverImageUrl protocols and ignores poisoned non-hex accentColor", () => {
    const { container } = render(
      <EventPoster
        event={{
          id: "0193e4a2-0000-7000-8000-000000000020",
          title: "Safe Poster",
          location: "Berlin",
          startAtUtc: "2026-12-10T20:00:00Z",
          coverImageUrl: "javascript:alert(1)",
          accentColor: "red; background-image: url(https://evil.test/x)"
        }}
      />
    )

    expect(container.querySelector("img")).toBeNull()
    const root = container.firstElementChild as HTMLElement
    expect(root.getAttribute("style")).not.toContain("evil.test")
    expect(root.getAttribute("style")).not.toContain("red;")
  })
})
