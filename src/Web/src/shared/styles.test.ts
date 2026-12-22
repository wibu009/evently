import { readFileSync } from "node:fs"
import path from "node:path"
import { describe, expect, it } from "vitest"

describe("Tailwind entry", () => {
  it("scans the whole web app, not just the Vite root of each app", () => {
    // Storefront, Studio and Console build with their own Vite root (src/apps/{storefront,studio,console}).
    // Without an explicit source, Tailwind only generated the classes used under that root and every shared
    // button, input and card lost its layout.
    const css = readFileSync(path.resolve(__dirname, "../index.css"), "utf8")

    expect(css).toMatch(/@import\s+"tailwindcss"\s+source\("\.\."\);/)
  })
})
