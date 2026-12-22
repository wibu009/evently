import { newBlock, templates, type ContentBlock, type ContentBlockKind, type ContentBlockStyle, type ContentBlockTone, type Template } from "@/shared/events"

/**
 * A kit is a finished starting point for one type of event: a look (one of the templates) and the sections such a
 * page needs, in a sensible order. Choosing one is all an organizer has to do; the rest is filling in names.
 */
export interface EventKit {
  id: EventKitId
  templateId: string
  sections: KitSection[]
}

interface KitSection {
  kind: ContentBlockKind
  style?: ContentBlockStyle
  tone?: ContentBlockTone
}

export const eventKitIds = [
  "concert",
  "festival",
  "nightlife",
  "theatre",
  "conference",
  "workshop",
  "exhibition",
  "sports",
  "charity",
  "family",
  "food",
  "community"
] as const
export type EventKitId = (typeof eventKitIds)[number]

export const eventKits: EventKit[] = [
  {
    id: "concert",
    templateId: "rave",
    sections: [
      { kind: "Lineup", style: "Showcase", tone: "Inverted" },
      { kind: "Countdown" },
      { kind: "About" },
      { kind: "Schedule", style: "List" },
      { kind: "Quotes", style: "Showcase", tone: "Accent" },
      { kind: "EntryRules", style: "Cards" },
      { kind: "Faq" },
      { kind: "Venue", tone: "Tinted" }
    ]
  },
  {
    id: "festival",
    templateId: "festival",
    sections: [
      { kind: "Countdown", tone: "Accent" },
      { kind: "Lineup", style: "Showcase" },
      { kind: "Schedule", style: "Cards", tone: "Tinted" },
      { kind: "Highlights", style: "Showcase" },
      { kind: "About" },
      { kind: "EntryRules", style: "Cards", tone: "Tinted" },
      { kind: "Faq" },
      { kind: "Venue" },
      { kind: "Sponsors", style: "Showcase", tone: "Tinted" }
    ]
  },
  {
    id: "nightlife",
    templateId: "cyber",
    sections: [
      { kind: "Lineup", style: "Cards" },
      { kind: "Highlights", style: "Cards", tone: "Accent" },
      { kind: "About" },
      { kind: "EntryRules", style: "List", tone: "Inverted" },
      { kind: "Venue" }
    ]
  },
  {
    id: "theatre",
    templateId: "opera",
    sections: [
      { kind: "About" },
      { kind: "Speakers", style: "Cards" },
      { kind: "Quotes", style: "Showcase", tone: "Inverted" },
      { kind: "Schedule", style: "List" },
      { kind: "EntryRules", style: "List", tone: "Tinted" },
      { kind: "Faq" },
      { kind: "Venue" }
    ]
  },
  {
    id: "conference",
    templateId: "conference",
    sections: [
      { kind: "Numbers", tone: "Inverted" },
      { kind: "About" },
      { kind: "Speakers", style: "Cards" },
      { kind: "Schedule", style: "List", tone: "Tinted" },
      { kind: "Highlights", style: "Cards" },
      { kind: "Sponsors", style: "Showcase" },
      { kind: "Faq", tone: "Tinted" },
      { kind: "Venue" }
    ]
  },
  {
    id: "workshop",
    templateId: "atelier",
    sections: [
      { kind: "About" },
      { kind: "Highlights", style: "List" },
      { kind: "Speakers", style: "Showcase", tone: "Tinted" },
      { kind: "Schedule", style: "List" },
      { kind: "Faq", tone: "Tinted" },
      { kind: "Venue" }
    ]
  },
  {
    id: "exhibition",
    templateId: "museum",
    sections: [
      { kind: "Text", style: "Showcase" },
      { kind: "About" },
      { kind: "Highlights", style: "Showcase" },
      { kind: "Speakers", style: "List", tone: "Tinted" },
      { kind: "EntryRules", style: "List" },
      { kind: "Venue" },
      { kind: "Sponsors", tone: "Tinted" }
    ]
  },
  {
    id: "sports",
    templateId: "stadium",
    sections: [
      { kind: "Countdown", tone: "Inverted" },
      { kind: "Lineup", style: "Cards" },
      { kind: "Numbers", tone: "Accent" },
      { kind: "Schedule", style: "List" },
      { kind: "About" },
      { kind: "EntryRules", style: "Cards", tone: "Tinted" },
      { kind: "Faq" },
      { kind: "Venue" },
      { kind: "Sponsors", tone: "Tinted" }
    ]
  },
  {
    id: "charity",
    templateId: "charity",
    sections: [
      { kind: "Text", style: "Showcase" },
      { kind: "Numbers", tone: "Accent" },
      { kind: "About" },
      { kind: "Highlights", style: "Cards", tone: "Tinted" },
      { kind: "Quotes", style: "Cards" },
      { kind: "Schedule", style: "List" },
      { kind: "Faq", tone: "Tinted" },
      { kind: "Venue" },
      { kind: "Sponsors" }
    ]
  },
  {
    id: "family",
    templateId: "carnival",
    sections: [
      { kind: "Highlights", style: "Cards" },
      { kind: "About" },
      { kind: "Schedule", style: "Cards", tone: "Accent" },
      { kind: "EntryRules", style: "Cards" },
      { kind: "Faq", tone: "Tinted" },
      { kind: "Venue" }
    ]
  },
  {
    id: "food",
    templateId: "botanical",
    sections: [
      { kind: "About" },
      { kind: "Highlights", style: "Showcase", tone: "Tinted" },
      { kind: "Speakers", style: "Cards" },
      { kind: "Schedule", style: "List" },
      { kind: "Faq", tone: "Tinted" },
      { kind: "Venue" }
    ]
  },
  {
    id: "community",
    templateId: "brand",
    sections: [{ kind: "About" }, { kind: "Schedule", style: "List", tone: "Tinted" }, { kind: "Faq" }, { kind: "Venue" }]
  }
]

export function kitTemplate(kit: EventKit): Template {
  return templates.find((t) => t.id === kit.templateId) ?? templates[0]
}

/**
 * Arranges the page the way the kit suggests without losing anything already written: a section that exists keeps its
 * content and takes the place and look of the kit; sections the kit does not know stay on the page, before the venue.
 */
export function applyKit(current: ContentBlock[], kit: EventKit, starterQuestions: string[] = []): ContentBlock[] {
  const left = [...current]
  const arranged = kit.sections.map(({ kind, style = "Auto", tone = "Plain" }) => {
    const index = left.findIndex((b) => b.kind === kind)
    if (index >= 0) {
      const [existing] = left.splice(index, 1)
      return { ...existing, style, tone }
    }
    const items =
      kind === "Faq" ? starterQuestions.map((title) => ({ title, subtitle: null, label: null, detail: null, imageUrl: null, linkUrl: null })) : []
    return newBlock(kind, { style, tone, items })
  })
  // An empty section nobody wrote in is not worth carrying over from the previous kit.
  const kept = left.filter((b) => b.items.length > 0 || b.body?.trim() || b.heading?.trim())
  const venue = arranged.findIndex((b) => b.kind === "Venue")
  arranged.splice(venue < 0 ? arranged.length : venue, 0, ...kept)
  return arranged
}
