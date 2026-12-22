import { cleanup, render, screen } from "@testing-library/react"
import { afterEach, describe, expect, it } from "vitest"

import { ContentSections, newBlock } from "./content-blocks"
import type { ContentBlock, ContentItem } from "./types"
import { I18nProvider } from "@/shared/i18n"

const item = (patch: Partial<ContentItem>): ContentItem => ({ title: "", subtitle: null, label: null, detail: null, imageUrl: null, linkUrl: null, ...patch })
const page = {
  surfaceStyle: "Poster",
  cornerStyle: "Rounded",
  ornamentStyle: "None",
  headlineStyle: "Uppercase",
  startAtUtc: new Date(Date.now() + 90_000_000).toISOString()
} as const

const show = (blocks: ContentBlock[]) =>
  render(
    <I18nProvider>
      <ContentSections blocks={blocks} page={page} about={<p>the description</p>} venue={<p>the venue</p>} />
    </I18nProvider>
  )

afterEach(cleanup)

describe("ContentSections", () => {
  it("follows the organizer's order and leaves out hidden and empty sections", () => {
    const { container } = show([
      newBlock("Venue"),
      newBlock("Lineup", { items: [item({ title: "Mira Sol" })] }),
      newBlock("Speakers", { isVisible: false, items: [item({ title: "Secret guest" })] }),
      newBlock("Sponsors", { heading: "Nobody yet" }),
      newBlock("About")
    ])

    const text = container.textContent!
    expect(text.indexOf("the venue")).toBeLessThan(text.indexOf("Mira Sol"))
    expect(text.indexOf("Mira Sol")).toBeLessThan(text.indexOf("the description"))
    expect(screen.queryByText("Secret guest")).toBeNull()
    expect(screen.queryByText("Nobody yet")).toBeNull()
  })

  it("links only over https and never passes on trust or a referrer", () => {
    show([
      newBlock("Speakers", {
        items: [
          item({ title: "Safe", linkUrl: "https://speaker.example/me" }),
          item({ title: "Script", linkUrl: "javascript:alert(1)" }),
          item({ title: "Plain", linkUrl: "http://speaker.example" })
        ]
      })
    ])

    const links = screen.getAllByRole("link")
    expect(links).toHaveLength(1)
    expect(links[0]).toHaveAttribute("href", "https://speaker.example/me")
    expect(links[0].getAttribute("rel")).toBe("noopener noreferrer nofollow ugc")
  })

  it("renders markup typed by an organizer as text", () => {
    const { container } = show([newBlock("Text", { body: "<img src=x onerror=alert(1)>" })])

    expect(container.querySelector("img")).toBeNull()
    expect(container.textContent).toContain("<img src=x onerror=alert(1)>")
  })

  it.each(["Auto", "Cards", "List", "Showcase"] as const)("renders every kind in the %s arrangement", (style) => {
    const kinds = ["Lineup", "Schedule", "Speakers", "Sponsors", "Faq", "EntryRules", "Highlights", "Numbers", "Quotes"] as const
    const { container } = show([
      ...kinds.map((kind, i) => newBlock(kind, { style, tone: (["Plain", "Tinted", "Accent", "Inverted"] as const)[i % 4], items: [item({ title: `${kind} entry`, detail: "More" })] })),
      newBlock("Countdown", { style }),
      newBlock("Text", { style, body: "Free text" })
    ])

    for (const kind of kinds) expect(container.textContent).toContain(`${kind} entry`)
    expect(screen.getByRole("timer")).toBeInTheDocument()
    expect(container.textContent).toContain("Free text")
  })
})
