import { StrictMode } from "react"
import { createRoot } from "react-dom/client"
import { BrowserRouter } from "react-router"
import { QueryClient, QueryClientProvider } from "@tanstack/react-query"

import { AuthProvider } from "@/shared/auth"
import { I18nProvider } from "@/shared/i18n"
import { ApiError } from "@/shared/lib/http"
import { ThemeProvider } from "@/shared/theme"
import { Toaster } from "@/shared/ui/sonner"
import { TooltipProvider } from "@/shared/ui/tooltip"
import { ConsoleApp } from "./app"

import "@fontsource-variable/bricolage-grotesque"
import "@fontsource-variable/geist"
import "@fontsource-variable/jetbrains-mono"
import "../../index.css"

const queryClient = new QueryClient({
  defaultOptions: {
    queries: {
      retry: (failureCount, error) =>
        !(error instanceof ApiError && error.status >= 400 && error.status < 500) && failureCount < 2,
      refetchOnWindowFocus: true,
      staleTime: 10_000
    },
    mutations: { retry: false }
  }
})

createRoot(document.getElementById("root")!).render(
  <StrictMode>
    <QueryClientProvider client={queryClient}>
      <I18nProvider>
        <ThemeProvider defaultTheme="dark">
          <AuthProvider>
            <TooltipProvider delayDuration={200}>
              <BrowserRouter>
                <ConsoleApp />
              </BrowserRouter>
              <Toaster position="bottom-right" richColors closeButton />
            </TooltipProvider>
          </AuthProvider>
        </ThemeProvider>
      </I18nProvider>
    </QueryClientProvider>
  </StrictMode>
)
