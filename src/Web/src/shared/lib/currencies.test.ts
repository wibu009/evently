import { readFileSync } from "node:fs"
import path from "node:path"
import { describe, expect, it } from "vitest"

import { CURRENCIES, currencyStep, isSellablePrice, refundTotal } from "./currencies"
import { formatMoney } from "./format"

describe("currencies", () => {
  it("matches the server's list", () => {
    const source = readFileSync(path.resolve(__dirname, "../../../../Common/Evently.Common.Domain/Money/Currencies.cs"), "utf8")
    const server = [...source.matchAll(/new\("([A-Z]{3})", (\d), ([\d._]+)m\)/g)].map((m) => ({
      code: m[1],
      decimals: Number(m[2]),
      lowestPrice: Number(m[3]!.replaceAll("_", ""))
    }))

    expect(server.length).toBeGreaterThan(10)
    expect(CURRENCIES).toEqual(server)
  })

  it("asks for whole amounts where the currency has no cents", () => {
    expect(currencyStep("vnd")).toBe("1")
    expect(currencyStep("JPY")).toBe("1")
    expect(currencyStep("EUR")).toBe("0.01")
  })

  it("knows a price that kept its number in the wrong currency", () => {
    expect(isSellablePrice(0, "VND")).toBe(true)
    expect(isSellablePrice(25, "VND")).toBe(false)
    expect(isSellablePrice(25, "USD")).toBe(true)
  })

  it("pays back at most what is left, and is not fooled by rounding", () => {
    expect(refundTotal([25, 25], 45)).toEqual({ amount: 45, reduced: true })
    expect(refundTotal([25], 45)).toEqual({ amount: 25, reduced: false })
    expect(refundTotal([0.1, 0.2], 0.3)).toEqual({ amount: 0.3, reduced: false })
  })

  it("never shows two dollars the same way", () => {
    const shown = ["USD", "CAD", "AUD", "NZD", "SGD", "HKD"].map((code) => formatMoney(28, code, "en-US"))
    expect(new Set(shown).size).toBe(shown.length)
    expect(new Set(["SEK", "NOK", "DKK"].map((code) => formatMoney(28, code, "en-US"))).size).toBe(3)
  })
})
