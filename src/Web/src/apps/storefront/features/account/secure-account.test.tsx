import { cleanup, fireEvent, render, screen } from "@testing-library/react"
import { QueryClient, QueryClientProvider } from "@tanstack/react-query"
import { afterEach, beforeEach, describe, expect, it, vi } from "vitest"

const secureMyAccount = vi.fn()
vi.mock("./api", () => ({ usersApi: { secureMyAccount } }))

const { userManager } = await import("@/shared/auth/session")
const { SecureAccount } = await import("./secure-account")

function open() {
  render(
    <QueryClientProvider client={new QueryClient()}>
      <SecureAccount email="fan@evently.test" />
    </QueryClientProvider>
  )
  fireEvent.click(screen.getByRole("button", { name: "Lock my account" }))
}

describe("SecureAccount", () => {
  beforeEach(() => secureMyAccount.mockReset())
  afterEach(cleanup)

  it("locks nothing before the owner confirms", () => {
    open()

    expect(screen.getByText("Lock your account now?")).toBeInTheDocument()
    expect(secureMyAccount).not.toHaveBeenCalled()
  })

  it.each([
    [true, /Open the email we sent to fan@evently.test/],
    [false, /Forgot password/]
  ])("says how to get back in (email sent: %s)", async (emailSent, message) => {
    secureMyAccount.mockResolvedValue({ emailSent })
    open()
    fireEvent.click(screen.getByRole("button", { name: "Lock my account" }))

    expect(await screen.findByText(message)).toBeInTheDocument()
    expect(secureMyAccount).toHaveBeenCalledOnce()
  })

  it("drops the session without telling the page, which would jump to the sign-in screen", async () => {
    vi.spyOn(userManager, "getUser").mockResolvedValue({} as never)
    const announced = vi.spyOn(userManager, "removeUser").mockResolvedValue()
    const dropped = vi.spyOn(userManager, "storeUser").mockResolvedValue()
    secureMyAccount.mockResolvedValue({ emailSent: true })
    open()
    fireEvent.click(screen.getByRole("button", { name: "Lock my account" }))
    fireEvent.click(await screen.findByRole("button", { name: "Got it" }))

    await vi.waitFor(() => expect(dropped).toHaveBeenCalledWith(null))
    expect(announced).not.toHaveBeenCalled()
  })
})
