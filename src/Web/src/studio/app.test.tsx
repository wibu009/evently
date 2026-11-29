import { render, screen } from "@testing-library/react"
import { QueryClient, QueryClientProvider } from "@tanstack/react-query"
import { MemoryRouter } from "react-router"
import { describe, expect, it, vi } from "vitest"

vi.mock("@/features/auth/session", async (importOriginal) => ({
  ...(await importOriginal<object>()),
  // The code exchange never finishes here: the test is about what renders while it runs.
  completeSignIn: vi.fn(() => new Promise(() => {}))
}))

const { StudioApp } = await import("./app")

describe("Studio sign-in callback", () => {
  it("renders without an organization context (it used to crash every Studio sign-in)", async () => {
    // The page reads code/state from window.location, which MemoryRouter does not set.
    window.history.replaceState(null, "", "/auth/callback?code=abc&state=xyz")

    render(
      <QueryClientProvider client={new QueryClient()}>
        <MemoryRouter initialEntries={["/auth/callback?code=abc&state=xyz"]}>
          <StudioApp />
        </MemoryRouter>
      </QueryClientProvider>
    )

    expect(await screen.findByText("Signing you in…")).toBeInTheDocument()
  })
})
