import { lazy, Suspense } from "react"
import { Navigate, Route, Routes } from "react-router"

import { AppShell } from "./shell"
import { RouteErrorBoundary } from "@/shared/components/error-boundary"
import { RequireAuth } from "@/shared/auth"
import { LoadingState } from "@/shared/components/states"

const page = <T extends Record<string, React.ComponentType>>(loader: () => Promise<T>, name: keyof T) =>
  lazy(() => loader().then((m) => ({ default: m[name] as React.ComponentType })))

// Storefront only. Organizer tooling lives in Studio (apps/studio) and platform tooling in
// Console (apps/console): separate apps, separate sign-ins, never part of this bundle.
const LandingPage = page(() => import("./features/marketing/pages/landing.page"), "LandingPage")
const OrganizersPage = page(() => import("./features/marketing/pages/organizers.page"), "OrganizersPage")
const AuthCallbackPage = page(() => import("@/shared/auth/pages/auth-callback.page"), "AuthCallbackPage")
const CatalogPage = page(() => import("./features/catalog/pages/catalog.page"), "CatalogPage")
const EventDetailPage = page(() => import("./features/catalog/pages/event-detail.page"), "EventDetailPage")
const CartPage = page(() => import("./features/cart/pages/cart.page"), "CartPage")
const OrdersPage = page(() => import("./features/orders/pages/orders.page"), "OrdersPage")
const OrderDetailPage = page(() => import("./features/orders/pages/order-detail.page"), "OrderDetailPage")
const ReceiptPage = page(() => import("./features/orders/pages/receipt.page"), "ReceiptPage")
const PaymentsPage = page(() => import("./features/orders/pages/payments.page"), "PaymentsPage")
const TicketsPage = page(() => import("./features/tickets/pages/tickets.page"), "TicketsPage")
const TransfersPage = page(() => import("./features/tickets/pages/transfers.page"), "TransfersPage")
const OrganizerPage = page(() => import("./features/catalog/pages/organizer.page"), "OrganizerPage")
const WaitingListPage = page(() => import("./features/waiting-list/pages/waiting-list.page"), "WaitingListPage")
const ProfilePage = page(() => import("./features/account/pages/profile.page"), "ProfilePage")
const NotFoundPage = page(() => import("./not-found.page"), "NotFoundPage")

function Page({ children }: { children: React.ReactNode }) {
  return (
    <RouteErrorBoundary>
      <Suspense fallback={<LoadingState className="min-h-[50svh]" />}>{children}</Suspense>
    </RouteErrorBoundary>
  )
}

export function App() {
  return (
    <Routes>
      {/* Full-bleed marketing pages manage their own layout width. */}
      <Route element={<AppShell bleed />}>
        <Route path="/" element={<Page><LandingPage /></Page>} />
        <Route path="/organizers" element={<Page><OrganizersPage /></Page>} />
        {/* Event & organizer pages paint edge to edge in the organizer's own theme. */}
        <Route path="/events/:eventId" element={<Page><EventDetailPage /></Page>} />
        <Route path="/o/:slug" element={<Page><OrganizerPage /></Page>} />
      </Route>

      <Route element={<AppShell />}>
        {/* Public: browsing never requires a login. */}
        <Route path="/events" element={<Page><CatalogPage /></Page>} />
        <Route path="/auth/callback" element={<Page><AuthCallbackPage /></Page>} />
        <Route path="/login" element={<Navigate to="/" replace />} />

        <Route element={<RequireAuth />}>
          <Route path="/cart" element={<Page><CartPage /></Page>} />
          <Route path="/orders" element={<Page><OrdersPage /></Page>} />
          <Route path="/orders/:orderId" element={<Page><OrderDetailPage /></Page>} />
          <Route path="/orders/:orderId/receipt" element={<Page><ReceiptPage /></Page>} />
          <Route path="/payments" element={<Page><PaymentsPage /></Page>} />
          <Route path="/tickets" element={<Page><TicketsPage /></Page>} />
          <Route path="/transfers" element={<Page><TransfersPage /></Page>} />
          <Route path="/waiting-list" element={<Page><WaitingListPage /></Page>} />
          <Route path="/profile" element={<Page><ProfilePage /></Page>} />
        </Route>

        <Route path="*" element={<Page><NotFoundPage /></Page>} />
      </Route>
    </Routes>
  )
}
