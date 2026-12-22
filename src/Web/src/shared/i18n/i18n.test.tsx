import { render, screen } from "@testing-library/react"
import userEvent from "@testing-library/user-event"
import { beforeEach, describe, expect, it } from "vitest"

import { I18nProvider, setActiveLocale, translate } from "./index"
import { LanguageSwitcher } from "./language-switcher"
import { DEFAULT_LOCALE, MESSAGES, SUPPORTED_LOCALES } from "./locales"
import { formatMoney } from "@/shared/lib/format"
import { whenLabel } from "@/shared/events/catalog"

function collectLeafKeys(obj: Record<string, unknown>, prefix = ""): string[] {
  const keys: string[] = []
  for (const [k, v] of Object.entries(obj)) {
    const path = prefix ? `${prefix}.${k}` : k
    if (typeof v === "string") {
      keys.push(path)
    } else if (v && typeof v === "object") {
      keys.push(...collectLeafKeys(v as Record<string, unknown>, path))
    }
  }
  return keys.sort()
}

describe("i18n base & Vietnamese locale", () => {
  beforeEach(() => {
    localStorage.clear()
    setActiveLocale(DEFAULT_LOCALE)
  })

  it("uses only {{name}} placeholders, and the same ones in every language", () => {
    // Regression: "{time}" is not a placeholder, so the Console showed it as it was.
    const texts = (obj: object, prefix = ""): [string, string][] =>
      Object.entries(obj).flatMap(([k, v]) => (typeof v === "string" ? [[prefix + k, v] as [string, string]] : texts(v as object, `${prefix}${k}.`)))
    const names = (text: string) => [...text.matchAll(/\{\{(\w+)\}\}/g)].map((m) => m[1]).sort()
    const english = Object.fromEntries(texts(MESSAGES.en))

    for (const { code: locale } of SUPPORTED_LOCALES) {
      for (const [key, text] of texts(MESSAGES[locale])) {
        expect(text.replace(/\{\{\w+\}\}/g, ""), `${locale} ${key}`).not.toMatch(/[{}]/)
        expect([...new Set(names(text))], `${locale} ${key}`).toEqual([...new Set(names(english[key]))])
      }
    }
  })

  it("ensures every registered locale defines the exact same keys as English", () => {
    const baseKeys = collectLeafKeys(MESSAGES[DEFAULT_LOCALE])
    expect(baseKeys.length).toBeGreaterThan(100)

    for (const meta of SUPPORTED_LOCALES) {
      const localeKeys = collectLeafKeys(MESSAGES[meta.code])
      expect(localeKeys, `Locale '${meta.code}' keys drifted from '${DEFAULT_LOCALE}'`).toEqual(baseKeys)
    }
  })

  it("interpolates parameters and formats labels in English and Vietnamese", () => {
    setActiveLocale("en")
    expect(translate("catalog.fromPrice", { price: "$25" })).toBe("from $25")
    expect(whenLabel(new Date().toISOString())).toBe("Tonight")

    setActiveLocale("vi")
    expect(translate("catalog.fromPrice", { price: "25 US$" })).toBe("từ 25 US$")
    expect(whenLabel(new Date().toISOString())).toBe("Tối nay")
    expect(formatMoney(100000, "VND")).toContain("100.000")
  })

  it("switches locales via LanguageSwitcher, persists choice, and updates <html lang>", async () => {
    const user = userEvent.setup()

    render(
      <I18nProvider defaultLocale="en">
        <LanguageSwitcher />
      </I18nProvider>
    )

    expect(document.documentElement.lang).toBe("en")
    await user.click(screen.getByRole("button", { name: /language/i }))
    await user.click(screen.getByRole("menuitem", { name: "Tiếng Việt" }))

    expect(document.documentElement.lang).toBe("vi")
    expect(localStorage.getItem("evently-locale")).toBe("vi")
    expect(screen.getByRole("button", { name: "Ngôn ngữ" })).toHaveTextContent("VI")
  })
})
