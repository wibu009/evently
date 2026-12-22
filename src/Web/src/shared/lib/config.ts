export type AppName = "storefront" | "studio" | "console"

export const config = {
  app: ((import.meta.env.VITE_APP as AppName | undefined) ?? "storefront") as AppName,
  apiBaseUrl: import.meta.env.VITE_API_BASE_URL ?? "http://localhost:5000",
  ticketingBaseUrl: import.meta.env.VITE_TICKETING_BASE_URL ?? "http://localhost:5004",
  paymentsBaseUrl: import.meta.env.VITE_PAYMENTS_BASE_URL ?? "http://localhost:5006",
  storefrontUrl: import.meta.env.VITE_STOREFRONT_URL ?? "http://localhost:5173",
  /** Where organizers work: a separate app and OIDC client. */
  studioUrl: import.meta.env.VITE_STUDIO_URL ?? "http://localhost:5174",
  /** Evently staff only. Never linked from the storefront. */
  consoleUrl: import.meta.env.VITE_CONSOLE_URL ?? "http://localhost:5175",
  oidc: {
    authority: import.meta.env.VITE_OIDC_AUTHORITY ?? "http://localhost:18080/realms/evently",
    clientId: import.meta.env.VITE_OIDC_CLIENT_ID ?? "evently-public-client",
    /** Studio and Console always ask for LoA 2 (second factor). */
    acrValues: import.meta.env.VITE_OIDC_ACR_VALUES as string | undefined
  }
} as const
