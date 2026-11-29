import { describe, expect, it } from "vitest"

import { contrastRatio, isHex, templates } from "./design"
import { parseCoordinates } from "./sections"

describe("contrastRatio", () => {
  it("matches the WCAG reference values", () => {
    expect(contrastRatio("#000000", "#ffffff")).toBeCloseTo(21, 1)
    expect(contrastRatio("#777777", "#ffffff")).toBeCloseTo(4.48, 1)
  })

  it("is symmetric and rejects malformed colours", () => {
    expect(contrastRatio("#121210", "#f4efe4")).toBeCloseTo(contrastRatio("#f4efe4", "#121210")!, 5)
    expect(contrastRatio("red", "#fff")).toBeNull()
  })

  it("every template that paints the page passes AA, like the API requires", () => {
    for (const template of templates.filter((t) => t.design.usePalette)) {
      expect(contrastRatio(template.design.backgroundColor, template.design.foregroundColor), template.name).toBeGreaterThanOrEqual(4.5)
      expect(isHex(template.design.accentColor)).toBe(true)
    }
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
