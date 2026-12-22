import { StrictMode } from "react"
import { createRoot } from "react-dom/client"

import { BrowserRouter } from "react-router"
import { QueryClient, QueryClientProvider } from "@tanstack/react-query"

import { App } from "./app"
import { I18nProvider } from "@/shared/i18n"
import { ThemeProvider } from "@/shared/theme"
import { Toaster } from "@/shared/ui/sonner"
import { TooltipProvider } from "@/shared/ui/tooltip"
import { AuthProvider, PermissionsProvider } from "@/shared/auth"
import { ApiError } from "@/shared/lib/http"
import "@fontsource-variable/bricolage-grotesque"
import "@fontsource-variable/geist"
import "@fontsource-variable/jetbrains-mono"
import "@fontsource-variable/cormorant-garamond"
import "@fontsource-variable/cormorant-garamond/wght-italic.css"
import "@fontsource-variable/playfair-display"
import "@fontsource-variable/playfair-display/wght-italic.css"
import "@fontsource-variable/fraunces"
import "@fontsource-variable/fraunces/wght-italic.css"
import "@fontsource-variable/unbounded"
import "@fontsource-variable/oswald"
import "@fontsource-variable/space-grotesk"
import "../../index.css"

const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      // Client errors (401/403/404/validation) are final — retrying only delays the UI.
      retry: (failureCount, error) =>
        !(error instanceof ApiError && error.status >= 400 && error.status < 500) && failureCount < 2,
      refetchOnWindowFocus: false,
      staleTime: 30_000
    },
    mutations: {
      retry: false
    }
  }
})

createRoot(document.getElementById("root")!).render(
  <StrictMode>
    <QueryClientProvider client={queryClient}>
      <I18nProvider>
        <ThemeProvider defaultTheme="dark">
          <AuthProvider>
            <PermissionsProvider>
              <TooltipProvider delayDuration={200}>
                <BrowserRouter>
                  <App />
                </BrowserRouter>
                <Toaster position="bottom-right" richColors closeButton />
              </TooltipProvider>
            </PermissionsProvider>
          </AuthProvider>
        </ThemeProvider>
      </I18nProvider>
    </QueryClientProvider>
  </StrictMode>
)
