import { describe, expect, it } from "vitest"

/**
 * UI text lives in the locale files only. This scans the sources of the buyer app, the shared components and the door
 * page for text a Vietnamese visitor would see in English. The rest of Studio and the Console is not covered yet.
 */
const sources = {
  ...import.meta.glob<string>("../../apps/storefront/**/*.tsx", { query: "?raw", import: "default", eager: true }),
  ...import.meta.glob<string>("../**/*.tsx", { query: "?raw", import: "default", eager: true }),
  ...import.meta.glob<string>("../../apps/studio/features/door/*.tsx", { query: "?raw", import: "default", eager: true })
}

/** Names and formats that read the same in every language. */
const SAME_EVERYWHERE = new Set(["Evently", "evently", "Email", "SUMMER10", "https://...", "friend@example.com", "you@example.com"])

const TEXT_ATTRIBUTE = /\s(?:title|label|description|placeholder|aria-label|alt|eyebrow|actionLabel)=(?:"([^"]*)"|\{`([^`]*)`\})/g
const JSX_TEXT = /(?<!=)>([^<>{}();=]*)(?=<\/?[a-zA-Z]|\{)/g
const TOAST = /toast\.\w+\(\s*["`]([^"`]*)["`]/g

/** What follows the ">" of a type, an arrow or a CSS selector is code. */
const CODE = /^(?:[&,:?]|return\b|export\b)|\]/

const isText = (text: string) =>
  !CODE.test(text) &&
  /[A-Za-z]{2,}/.test(text.replace(/\$\{[^}]*\}/g, "").replace(/&\w+;/g, "")) &&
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

  it("does not appear where buyers and door staff can see it", () => {
    expect(Object.keys(sources).length).toBeGreaterThan(50)

    const found = Object.entries(sources)
      .filter(([path]) => !path.includes(".test.") && path !== "./index.tsx")
      .flatMap(([path, source]) => hardcoded(source).map((text) => `${path}: ${text}`))

    expect(found).toEqual([])
  })
})
