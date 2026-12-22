import { describe, expect, it } from "vitest"

import { safeHttpUrl } from "@/shared/lib/safe-url"
import { contrastRatio, deriveCounterpartPalette, isHex, resolvePagePalette, templates } from "./design"
import { parseCoordinates } from "../features/events/sections"

describe("contrastRatio", () => {
  it("matches the WCAG reference values", () => {
    expect(contrastRatio("#000000", "#ffffff")).toBeCloseTo(21, 1)
    expect(contrastRatio("#777777", "#ffffff")).toBeCloseTo(4.48, 1)
  })

  it("is symmetric and rejects malformed colours", () => {
    expect(contrastRatio("#121210", "#f4efe4")).toBeCloseTo(contrastRatio("#f4efe4", "#121210")!, 5)
    expect(contrastRatio("red", "#fff")).toBeNull()
  })

  it("every template passes AA (>= 4.5:1) in BOTH Light and Dark modes", () => {
    expect(templates.length).toBeGreaterThanOrEqual(14)
    for (const template of templates) {
      expect(isHex(template.design.accentColor), `${template.name} light accent`).toBe(true)
      expect(isHex(template.design.darkAccentColor), `${template.name} dark accent`).toBe(true)

      if (template.design.usePalette) {
        expect(contrastRatio(template.design.backgroundColor, template.design.foregroundColor), `${template.name} light`).toBeGreaterThanOrEqual(4.5)
        expect(contrastRatio(template.design.darkBackgroundColor, template.design.darkForegroundColor), `${template.name} dark`).toBeGreaterThanOrEqual(4.5)
      }
    }
  })
})

describe("dual-mode palette synthesis", () => {
  it("derives readable Light and Dark counterparts across diverse hues", () => {
    const samples = [
      { backgroundColor: "#FAF5E8", foregroundColor: "#1D1610", accentColor: "#9A6B1E" },
      { backgroundColor: "#FF6A3D", foregroundColor: "#160F0A", accentColor: "#FFB321" },
      { backgroundColor: "#172045", foregroundColor: "#F2ECDF", accentColor: "#FF8FD1" },
      { backgroundColor: "#EFEFEF", foregroundColor: "#0D0D0D", accentColor: "#E02819" }
    ]

    for (const sample of samples) {
      const dark = deriveCounterpartPalette(sample, "dark")
      expect(contrastRatio(dark.backgroundColor, dark.foregroundColor)).toBeGreaterThanOrEqual(4.5)
      expect(isHex(dark.accentColor)).toBe(true)

      const light = deriveCounterpartPalette(dark, "light")
      expect(contrastRatio(light.backgroundColor, light.foregroundColor)).toBeGreaterThanOrEqual(4.5)
      expect(isHex(light.accentColor)).toBe(true)
    }
  })

  it("adapts legacy dark-only palettes when viewed in Light mode", () => {
    const legacyDark = {
      accentColor: "#D7FF3C",
      backgroundColor: "#121210",
      foregroundColor: "#F4EFE4",
      darkAccentColor: null,
      darkBackgroundColor: null,
      darkForegroundColor: null
    }

    const inDark = resolvePagePalette(legacyDark, "dark")
    expect(inDark.backgroundColor).toBe("#121210")

    const inLight = resolvePagePalette(legacyDark, "light")
    expect(inLight.hasCustomPalette).toBe(true)
    expect(inLight.backgroundColor).not.toBe("#121210")
    expect(contrastRatio(inLight.backgroundColor!, inLight.foregroundColor!)).toBeGreaterThanOrEqual(4.5)
  })
})

describe("safeHttpUrl", () => {
  it("accepts clean http/https URLs", () => {
    expect(safeHttpUrl("https://images.unsplash.com/photo-123?auto=format")).toBe("https://images.unsplash.com/photo-123?auto=format")
    expect(safeHttpUrl("http://localhost:3000/img.png")).toBe("http://localhost:3000/img.png")
  })

  it("blocks dangerous schemes, embedded credentials, and injection chars", () => {
    expect(safeHttpUrl("javascript:alert(1)")).toBeNull()
    expect(safeHttpUrl("data:text/html,<script>alert(1)</script>")).toBeNull()
    expect(safeHttpUrl("vbscript:msgbox(1)")).toBeNull()
    expect(safeHttpUrl("file:///etc/passwd")).toBeNull()
    expect(safeHttpUrl("https://user:pass@example.com/a.png")).toBeNull()
    expect(safeHttpUrl("https://example.com/a.png\"onerror=\"alert(1)")).toBeNull()
  })
})

describe("parseCoordinates", () => {
  it.each([
    ["38.7071, -9.1355", 38.7071, -9.1355],
    ["https://www.google.com/maps/place/Foo/@41.1496,-8.6109,17z/data=!3m1", 41.1496, -8.6109],
    ["https://www.openstreetmap.org/#map=17/52.5163/13.3777", 52.5163, 13.3777],
    ["https://maps.google.com/?q=10.7769,106.7009", 10.7769, 106.7009]
  ])("reads %s", (input, lat, lng) => {
    expect(parseCoordinates(input)).toEqual({ lat, lng })
  })

  it("refuses out-of-range or unreadable input", () => {
    expect(parseCoordinates("123, 456")).toBeNull()
    expect(parseCoordinates("the old warehouse")).toBeNull()
  })
})
