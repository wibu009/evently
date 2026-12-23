import { afterEach, describe, expect, it } from "vitest"

import { setActiveLocale } from "@/shared/i18n"
import { countryName } from "./countries"
import { formatMonth, formatPercent } from "./format"

/** The browser's own language is not the one chosen in the app. */
describe("names that come from the browser", () => {
  afterEach(() => setActiveLocale("en"))

  it("follow the chosen language, also after it changes", () => {
    expect(countryName("DE")).toBe("Germany")
    expect(formatPercent(0.0044)).toBe("0.44%")
    expect(formatMonth(3)).toBe("March")
    expect(formatMonth(3, 2026)).toBe("March 2026")

    setActiveLocale("vi")
    expect(countryName("DE")).toBe("Đức")
    expect(formatPercent(0.0044)).toBe("0,44%")
    expect(formatMonth(3)).toBe("Tháng 3")
    expect(formatMonth(3, 2026)).toMatch(/^Tháng 3.*2026$/)
  })
})
