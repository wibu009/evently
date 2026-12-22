import { describe, expect, it } from "vitest"

import { newBlock, templates, visibleSections, withBuiltInBlocks } from "@/shared/events"
import { en } from "@/shared/i18n/locales/en"
import { blockProblem, emptyItem, itemFields, MAX_BLOCKS, move, parseItems, toPayload } from "./block-editing"
import { applyKit, eventKitIds, eventKits } from "./event-kits"

const concert = eventKits.find((k) => k.id === "concert")!

describe("event kits", () => {
  it("cover every listed type with an existing template and the built-in sections exactly once", () => {
    expect(eventKits.map((k) => k.id)).toEqual([...eventKitIds])
    for (const kit of eventKits) {
      expect(templates.some((t) => t.id === kit.templateId), kit.id).toBe(true)
      expect(kit.sections.filter((s) => s.kind === "About"), kit.id).toHaveLength(1)
      expect(kit.sections.filter((s) => s.kind === "Venue"), kit.id).toHaveLength(1)
      expect(new Set(kit.sections.map((s) => s.kind)).size, kit.id).toBe(kit.sections.length)
      expect(kit.sections.length, kit.id).toBeLessThanOrEqual(MAX_BLOCKS)
    }
  })

  it("keep what the organizer wrote when another kit is applied", () => {
    const written = [
      newBlock("Lineup", { style: "List", items: [emptyItem({ title: "Mira Sol" })] }),
      newBlock("Text", { body: "Our story" }),
      newBlock("Numbers")
    ]

    const arranged = applyKit(written, concert)

    const lineup = arranged.find((b) => b.kind === "Lineup")!
    expect(lineup).toMatchObject({ style: "Showcase", tone: "Inverted", items: [{ title: "Mira Sol" }] })
    expect(arranged.some((b) => b.kind === "Text" && b.body === "Our story")).toBe(true)
    expect(arranged.some((b) => b.kind === "Numbers"), "an empty leftover is dropped").toBe(false)
    expect(arranged.at(-1)!.kind).toBe("Venue")
  })

  it("never publish a starter question without an answer", () => {
    const arranged = applyKit([], concert, ["When do doors open?"])
    const faq = arranged.find((b) => b.kind === "Faq")!

    expect(faq.items).toHaveLength(1)
    expect(visibleSections(arranged).some((b) => b.kind === "Faq")).toBe(false)
    faq.items[0].detail = "At six"
    expect(visibleSections(arranged).some((b) => b.kind === "Faq")).toBe(true)
  })
})

describe("section editing", () => {
  it("shows the description and the venue on pages nobody arranged", () => {
    expect(withBuiltInBlocks([]).map((b) => b.kind)).toEqual(["About", "Venue"])
    expect(withBuiltInBlocks([newBlock("Faq")]).map((b) => b.kind)).toEqual(["About", "Faq", "Venue"])
  })

  it("moves without touching the original and ignores impossible targets", () => {
    const list = ["a", "b", "c"]
    expect(move(list, 0, 2)).toEqual(["b", "c", "a"])
    expect(move(list, 0, 3)).toBe(list)
    expect(list).toEqual(["a", "b", "c"])
  })

  it("reads pasted lists, with fields in the order of the form", () => {
    expect(parseItems("Lineup", "Mira Sol\n\n  The Night Shift | Synthwave | 21:00 ")).toEqual([
      emptyItem({ title: "Mira Sol" }),
      emptyItem({ title: "The Night Shift", subtitle: "Synthwave", label: "21:00" })
    ])
    expect(parseItems("Schedule", "19:00\tDoors\nAfterparty")).toEqual([emptyItem({ label: "19:00", title: "Doors" }), emptyItem({ title: "Afterparty" })])
  })

  it("drops blank entries and turns blank texts into null before saving", () => {
    const [block] = toPayload([newBlock("Faq", { heading: "  ", items: [emptyItem(), emptyItem({ title: " Why? ", detail: " " })] })])
    expect(block.heading).toBeNull()
    expect(block.items).toEqual([emptyItem({ title: "Why?" })])
  })

  it("reports entries the server would refuse", () => {
    expect(blockProblem(newBlock("Lineup", { items: [emptyItem({ subtitle: "Jazz" })] }))).toBe("missingTitle")
    expect(blockProblem(newBlock("Sponsors", { items: [emptyItem({ title: "Acme", linkUrl: "javascript:alert(1)" })] }))).toBe("httpsOnly")
    expect(blockProblem(newBlock("Sponsors", { items: [emptyItem({ title: "Acme", linkUrl: "https://acme.example" })] }))).toBeNull()
  })

  it("has a label for every field of every kind", () => {
    const labels = en.studio.blocks.fields as Record<string, Record<string, string>>
    for (const [kind, fields] of Object.entries(itemFields)) {
      for (const field of fields) expect(labels[kind]?.[field], `${kind}.${field}`).toBeTruthy()
    }
  })
})
