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

export interface OrganizerProfile {
  id: string
  name: string
  slug: string
  description: string | null
  verified: boolean
  upcomingEvents: number
  ticketsSold: number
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

export type PageLayout = "Poster" | "Cinematic" | "Editorial" | "Split"
export type PageTypeface = "Grotesk" | "Serif" | "Mono" | "Condensed"
export type PageTexture = "Grain" | "None" | "Halftone" | "Grid"

export interface EventDetail {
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
  heroBannerUrl: string | null
  accentColor: string | null
  layout: PageLayout
  typeface: PageTypeface
  texture: PageTexture
  backgroundColor: string | null
  foregroundColor: string | null
  tagline: string | null
  venueName: string | null
  latitude: number | null
  longitude: number | null
  venueMapUrl: string | null
  images: EventImageResponse[]
  ticketTypes: TicketTypeResponse[]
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
