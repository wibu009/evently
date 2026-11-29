import { describe, expect, it, vi } from "vitest"

vi.mock("oidc-client-ts", () => ({
  UserManager: class {
    getUser = vi.fn().mockResolvedValue(null)
    removeUser = vi.fn()
    signinSilent = vi.fn()
  },
  WebStorageStateStore: class {}
}))

const { lastThirtyDays } = await import("./sales-chart")

describe("daily gross window", () => {
  it("always spans 30 calendar days ending on the latest sale, quiet days at zero", () => {
    const series = lastThirtyDays([
      { date: "2026-11-20", gross: 50, net: 50, ticketsSold: 1 },
      { date: "2026-11-29", gross: 400, net: 398, ticketsSold: 6 }
    ])

    expect(series).toHaveLength(30)
    expect(series[0].date).toBe("2026-10-31")
    expect(series[29]).toMatchObject({ date: "2026-11-29", gross: 400 })
    expect(series.find((d) => d.date === "2026-11-20")?.gross).toBe(50)
    expect(series.filter((d) => d.gross === 0)).toHaveLength(28)
  })
})
