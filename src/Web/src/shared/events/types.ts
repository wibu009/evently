export type EventStatus = "Draft" | "Published" | "Completed" | "Canceled"

/** The minimum a poster needs: shared by cards, carts and tickets. */
export interface EventSummary {
  id: string
  title: string
  location: string
  startAtUtc: string
  endAtUtc: string | null
  accentColor?: string | null
  coverImageUrl?: string | null
}

/** One storefront card, as `GET /discover` and `GET /events/browse` return it. */
export interface EventCardData {
  id: string
  title: string
  tagline: string | null
  startAtUtc: string
  endAtUtc: string | null
  venue: string
  coverUrl: string | null
  accentColor: string | null
  categoryName: string
  organizerName: string
  organizerSlug: string
  organizerVerified: boolean
  fromPrice: number | null
  currency: string | null
  compareAtPrice: number | null
  capacity: number | null
  ticketsSold: number
  ticketsSoldThisWeek: number
  publishedAtUtc: string | null
  soldOut: boolean
  sellingFast: boolean
}

export function toSummary(card: EventCardData): EventSummary {
  return {
    id: card.id,
    title: card.title,
    location: card.venue,
    startAtUtc: card.startAtUtc,
    endAtUtc: card.endAtUtc,
    accentColor: card.accentColor,
    coverImageUrl: card.coverUrl
  }
}

export type RailKey = "hot" | "selling-fast" | "weekend" | "deals" | "new" | "soon"

export interface DiscoveryRail {
  key: RailKey
  title: string
  subtitle: string
  events: EventCardData[]
}

export interface DiscoveryResponse {
  rails: DiscoveryRail[]
}

export interface BrowsePage {
  items: EventCardData[]
  nextCursor: string | null
}

export type PageLayout = "Poster" | "Cinematic" | "Editorial" | "Split" | "Classical" | "Gallery" | "Brutalist" | "Stage"
export type PageTypeface = "Grotesk" | "Serif" | "Mono" | "Condensed" | "Imperial" | "Editorial" | "AvantGarde" | "Kinetic"
export type PageTexture = "Grain" | "None" | "Halftone" | "Grid" | "Paper" | "ArtDeco" | "Aurora" | "Scanlines"
export type PageSurfaceStyle = "Poster" | "Classic" | "Gallery" | "Glass" | "Brutal"
export type PageCornerStyle = "Rounded" | "Sharp" | "Soft" | "Arch"
export type PageOrnamentStyle = "None" | "Filigree" | "Botanical" | "Geometric" | "Stamp"
export type PageHeadlineStyle = "Uppercase" | "TitleCase" | "Italic"
export type OrganizationEventListStyle = "Grid" | "Lineup" | "Editorial"

export interface PageAppearanceFields {
  layout: PageLayout
  typeface: PageTypeface
  texture: PageTexture
  surfaceStyle: PageSurfaceStyle
  cornerStyle: PageCornerStyle
  ornamentStyle: PageOrnamentStyle
  headlineStyle: PageHeadlineStyle
  accentColor: string | null
  backgroundColor: string | null
  foregroundColor: string | null
  darkAccentColor: string | null
  darkBackgroundColor: string | null
  darkForegroundColor: string | null
  tagline: string | null
  heroBannerUrl: string | null
}

export interface OrganizerProfile extends PageAppearanceFields {
  id: string
  name: string
  slug: string
  description: string | null
  verified: boolean
  upcomingEvents: number
  ticketsSold: number
  eventListStyle: OrganizationEventListStyle
  logoUrl: string | null
  websiteUrl: string | null
  location: string | null
}

export type MediaKind = "Image" | "Video" | "YouTube" | "Vimeo"

export interface EventImageResponse {
  imageId: string
  imageUrl: string
  isCover: boolean
  displayOrder: number
  kind: MediaKind
  externalId: string | null
  caption: string | null
}

export interface TicketPerk {
  kind: "Perk" | "Gift"
  title: string
  detail: string | null
  imageUrl: string | null
}

export interface TicketTypeResponse {
  ticketTypeId: string
  name: string
  price: number
  currency: string
  /** Capacity of the tier. Live stock comes from `GET /events/{id}/availability` (Ticketing). */
  quantity: number
  color: string | null
  backgroundImageUrl: string | null
  description: string | null
  zone: string | null
  compareAtPrice: number | null
  maxPerOrder: number
  perks: TicketPerk[]
}

export type ContentBlockKind =
  | "About"
  | "Venue"
  | "Lineup"
  | "Schedule"
  | "Speakers"
  | "Sponsors"
  | "Faq"
  | "EntryRules"
  | "Highlights"
  | "Numbers"
  | "Quotes"
  | "Text"
  | "Countdown"
export type ContentBlockStyle = "Auto" | "Cards" | "List" | "Showcase"
export type ContentBlockTone = "Plain" | "Tinted" | "Accent" | "Inverted"

/** One entry of a section: an artist, a session, a sponsor, a question… Which fields count depends on the kind. */
export interface ContentItem {
  title: string
  subtitle: string | null
  label: string | null
  detail: string | null
  imageUrl: string | null
  linkUrl: string | null
}

/** A section of the event page. The array order is the page order; public reads never carry hidden ones. */
export interface ContentBlock {
  kind: ContentBlockKind
  style: ContentBlockStyle
  tone: ContentBlockTone
  isVisible: boolean
  heading: string | null
  body: string | null
  items: ContentItem[]
}

export interface EventDetail extends PageAppearanceFields {
  id: string
  organizationId: string
  organizerName: string
  organizerSlug: string
  categoryId: string
  title: string
  description: string
  location: string
  startAtUtc: string
  endAtUtc: string | null
  status: EventStatus | string
  venueName: string | null
  latitude: number | null
  longitude: number | null
  venueMapUrl: string | null
  /** Every tier is priced and paid in it. */
  currency: string
  /** Until when buyers may give paid tickets back on their own (see refund-policy.ts). */
  refundPolicy: string
  images: EventImageResponse[]
  ticketTypes: TicketTypeResponse[]
  contentBlocks: ContentBlock[]
}

export interface TierAvailability {
  ticketTypeId: string
  capacity: number
  available: number
}

export interface EventAvailability {
  eventId: string
  onSale: boolean
  tiers: TierAvailability[]
}

export interface CategoryResponse {
  id: string
  name: string
  isArchived: boolean
}
