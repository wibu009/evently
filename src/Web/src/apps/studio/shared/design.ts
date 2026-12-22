import type {
  OrganizationEventListStyle,
  PageCornerStyle,
  PageHeadlineStyle,
  PageLayout,
  PageOrnamentStyle,
  PageSurfaceStyle,
  PageTexture,
  PageTypeface
} from "@/shared/events"

export {
  bestInkOn,
  contrastRatio,
  deriveCounterpartPalette,
  isDarkColor,
  isHex,
  relativeLuminance,
  resolvePagePalette,
  templates,
  type PaletteTriple,
  type ResolvedPagePalette,
  type Template,
  type TemplateCategory,
  type TemplateDesign
} from "@/shared/events"

export interface DesignState {
  layout: PageLayout
  typeface: PageTypeface
  texture: PageTexture
  surfaceStyle: PageSurfaceStyle
  cornerStyle: PageCornerStyle
  ornamentStyle: PageOrnamentStyle
  headlineStyle: PageHeadlineStyle
  accentColor: string
  backgroundColor: string
  foregroundColor: string
  darkAccentColor: string
  darkBackgroundColor: string
  darkForegroundColor: string
  usePalette: boolean
  useDarkPalette: boolean
  tagline: string
  heroBannerUrl: string
}

export interface OrganizationDesignState extends DesignState {
  eventListStyle: OrganizationEventListStyle
  logoUrl: string
  websiteUrl: string
  location: string
}
