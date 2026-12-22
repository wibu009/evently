import type { ContentBlock, ContentBlockKind, ContentItem } from "@/shared/events"

export const MAX_BLOCKS = 16
export const MAX_ITEMS = 40

export type ItemField = keyof ContentItem

/** The fields that make sense per kind, in the order of the form and of a pasted line. */
export const itemFields: Partial<Record<ContentBlockKind, ItemField[]>> = {
  Lineup: ["title", "subtitle", "label", "detail", "imageUrl", "linkUrl"],
  Schedule: ["label", "title", "subtitle", "detail"],
  Speakers: ["title", "subtitle", "detail", "label", "imageUrl", "linkUrl"],
  Sponsors: ["title", "label", "imageUrl", "linkUrl"],
  Faq: ["title", "detail"],
  EntryRules: ["title", "detail"],
  Highlights: ["title", "subtitle", "detail", "label", "imageUrl", "linkUrl"],
  Numbers: ["title", "subtitle"],
  Quotes: ["title", "subtitle", "label"]
}

export const fieldLimits: Record<ItemField, number> = { title: 160, subtitle: 120, label: 60, detail: 1000, imageUrl: 500, linkUrl: 500 }

/** Kinds an organizer can add; the description and the venue are always there. */
export const addableKinds: ContentBlockKind[] = [
  "Lineup",
  "Schedule",
  "Speakers",
  "Highlights",
  "EntryRules",
  "Faq",
  "Sponsors",
  "Numbers",
  "Quotes",
  "Text",
  "Countdown"
]

export const isBuiltIn = (kind: ContentBlockKind) => kind === "About" || kind === "Venue"

export const emptyItem = (patch: Partial<ContentItem> = {}): ContentItem => ({
  title: "",
  subtitle: null,
  label: null,
  detail: null,
  imageUrl: null,
  linkUrl: null,
  ...patch
})

export function move<T>(list: T[], from: number, to: number): T[] {
  if (from === to || from < 0 || to < 0 || from >= list.length || to >= list.length) return list
  const next = [...list]
  const [moved] = next.splice(from, 1)
  next.splice(to, 0, moved)
  return next
}

const isBlank = (item: ContentItem) => Object.values(item).every((v) => !v?.trim())

/** One entry per line, fields separated by "|" (or a tab, as pasted from a spreadsheet). */
export function parseItems(kind: ContentBlockKind, text: string): ContentItem[] {
  const fields = itemFields[kind] ?? []
  return text
    .split(/\r?\n/)
    .map((line) => {
      const parts = line.split(/\||\t/).map((p) => p.trim())
      // A plain list of names stays a list of names, also where the first field is not the name.
      const order = parts.length === 1 ? (["title"] as ItemField[]) : fields
      const item = emptyItem()
      order.forEach((field, i) => {
        const value = parts[i]?.slice(0, fieldLimits[field])
        if (value) item[field] = value
      })
      return item
    })
    .filter((item) => item.title)
}

export type BlockProblem = "missingTitle" | "httpsOnly"

export function blockProblem(block: ContentBlock): BlockProblem | null {
  if (block.items.some((i) => !isBlank(i) && !i.title.trim())) return "missingTitle"
  if (block.items.some((i) => i.linkUrl?.trim() && !/^https:\/\//i.test(i.linkUrl.trim()))) return "httpsOnly"
  return null
}

const clean = (value: string | null) => value?.trim() || null

/** What the server stores: blank entries are dropped, blank fields become null. */
export function toPayload(blocks: ContentBlock[]): ContentBlock[] {
  return blocks.map((b) => ({
    kind: b.kind,
    style: b.style,
    tone: b.tone,
    isVisible: b.isVisible,
    heading: clean(b.heading),
    body: clean(b.body),
    items: b.items
      .filter((i) => !isBlank(i))
      .map((i) => ({
        title: i.title.trim(),
        subtitle: clean(i.subtitle),
        label: clean(i.label),
        detail: clean(i.detail),
        imageUrl: clean(i.imageUrl),
        linkUrl: clean(i.linkUrl)
      }))
  }))
}
