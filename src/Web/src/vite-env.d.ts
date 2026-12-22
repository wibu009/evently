/// <reference types="vite/client" />

interface ImportMetaEnv {
  readonly VITE_API_BASE_URL?: string
  readonly VITE_TICKETING_BASE_URL?: string
  readonly VITE_PAYMENTS_BASE_URL?: string
  readonly VITE_OIDC_AUTHORITY?: string
  readonly VITE_OIDC_CLIENT_ID?: string
  readonly VITE_OIDC_ACR_VALUES?: string
  readonly VITE_APP?: string
  readonly VITE_STUDIO_URL?: string
  readonly VITE_CONSOLE_URL?: string
  readonly VITE_STOREFRONT_URL?: string
}

interface ImportMeta {
  readonly env: ImportMetaEnv
}
