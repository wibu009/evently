import { describe, expect, it } from "vitest"

/**
 * UI text lives in the locale files only. This scans the sources of all three apps and the shared components for text
 * a Vietnamese user would see in English.
 */
const sources = {
  ...import.meta.glob<string>("../../apps/**/*.tsx", { query: "?raw", import: "default", eager: true }),
  ...import.meta.glob<string>("../**/*.tsx", { query: "?raw", import: "default", eager: true })
}

/** Names, formats and examples that read the same in every language. */
const SAME_EVERYWHERE = new Set([
  "Evently",
  "evently",
  "evently/o/",
  "Email",
  "SUMMER10",
  "EARLYBIRD",
  "Midnight Sound Collective",
  "https://...",
  "friend@example.com",
  "you@example.com",
  "crew@yourvenue.com",
  "#ff5a36",
  "Aa",
  "· SHA-256",
  // Payment providers, and the names of the keys exactly as their own pages show them.
  "Stripe",
  "PayOS · VietQR",
  "my.payos.vn",
  "Client ID",
  "API key"
])

const TEXT_ATTRIBUTE = /\s(?:title|label|description|placeholder|aria-label|alt|eyebrow|actionLabel)=(?:"([^"]*)"|\{`([^`]*)`\})/g
const JSX_TEXT = /(?<!=)>([^<>{}();=]*)(?=<\/?[a-zA-Z]|\{)/g
const TOAST = /toast\.\w+\(\s*["`]([^"`]*)["`]/g

/** What follows the ">" of a type, an arrow or a CSS selector is code. */
const CODE = /^(?:[&,:?]|return\b|export\b)|\]/

const isText = (text: string) =>
  !CODE.test(text) &&
  /[A-Za-z]{2,}/.test(text.replace(/\$\{[^}]*\}/g, "").replace(/&\w+;/g, "")) &&
  !/^https:\/\/\S+$/.test(text) &&
  !SAME_EVERYWHERE.has(text)

function hardcoded(source: string): string[] {
  const code = source.replace(/\/\*[\s\S]*?\*\//g, "").replace(/^\s*\/\/.*$/gm, "")
  return [TEXT_ATTRIBUTE, JSX_TEXT, TOAST].flatMap((pattern) =>
    [...code.matchAll(pattern)].map((m) => (m[1] ?? m[2] ?? "").trim()).filter(isText)
  )
}

describe("hardcoded UI text", () => {
  it("is recognized in elements, attributes and toasts", () => {
    expect(hardcoded('<p className="x">Sold out</p>')).toEqual(["Sold out"])
    expect(hardcoded('<p><X /> Print it</p><Icon title="Close it" />')).toEqual(["Close it", "Print it"])
    expect(hardcoded('toast.success("Saved")')).toEqual(["Saved"])
    expect(hardcoded('<p aria-label={t("a.b")}>{t("c.d")} · 1</p>')).toEqual([])
  })

  it("does not appear in any app", () => {
    expect(Object.keys(sources).length).toBeGreaterThan(80)

    const found = Object.entries(sources)
      .filter(([path]) => !path.includes(".test.") && path !== "./index.tsx")
      .flatMap(([path, source]) => hardcoded(source).map((text) => `${path}: ${text}`))

    expect(found).toEqual([])
  })
})
