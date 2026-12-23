import { lazy, Suspense } from "react"
import { Navigate, Outlet, Route, Routes } from "react-router"

import { RouteErrorBoundary } from "@/shared/components/error-boundary"
import { RequireAuth } from "@/shared/auth"
import { useI18n } from "@/shared/i18n"
import { LoadingState } from "@/shared/components/states"
import { OrgProvider, useOrg } from "./shared/org-context"
import { StudioShell } from "./shell"
import type { OrgCapability } from "./shared/types"

const page = <T extends Record<string, React.ComponentType>>(loader: () => Promise<T>, name: keyof T) =>
  lazy(() => loader().then((m) => ({ default: m[name] as React.ComponentType })))

const AuthCallbackPage = page(() => import("@/shared/auth/pages/auth-callback.page"), "AuthCallbackPage")
const OnboardingPage = page(() => import("./features/onboarding/onboarding.page"), "OnboardingPage")
const OverviewPage = page(() => import("./features/overview/overview.page"), "OverviewPage")
const EventsPage = page(() => import("./features/events/events.page"), "EventsPage")
const EventEditorPage = page(() => import("./features/events/event-editor.page"), "EventEditorPage")
const DoorPage = page(() => import("./features/door/door.page"), "DoorPage")
const PromoCodesPage = page(() => import("./features/promotions/promo-codes.page"), "PromoCodesPage")
const SalesPage = page(() => import("./features/sales/sales.page"), "SalesPage")
const PaymentsPage = page(() => import("./features/payments/payments.page"), "PaymentsPage")
const TeamPage = page(() => import("./features/team/team.page"), "TeamPage")
const ActivityPage = page(() => import("./features/activity/activity.page"), "ActivityPage")
const BrandPage = page(() => import("./features/brand/brand.page"), "BrandPage")
const SettingsPage = page(() => import("./features/settings/settings.page"), "SettingsPage")
const LegalPage = page(() => import("./features/legal/legal.page"), "LegalPage")
const StatementPage = page(() => import("./features/sales/statement.page"), "StatementPage")

function Page({ capability, children }: { capability?: OrgCapability; children: React.ReactNode }) {
  const { t } = useI18n()
  const { can } = useOrg()
  const content = <Suspense fallback={<LoadingState className="min-h-[50svh]" />}>{children}</Suspense>

  if (capability && !can(capability)) {
    return (
      <div className="flex min-h-[50svh] flex-col items-center justify-center gap-3 text-center">
        <p className="text-display text-4xl uppercase">{t("studio.notYourRole")}</p>
        <p className="max-w-sm text-muted-foreground">{t("studio.notYourRoleDesc")}</p>
      </div>
    )
  }

  return <RouteErrorBoundary>{content}</RouteErrorBoundary>
}

/** Before the first organization exists there is nothing to show but onboarding. */
function RequireOrganization() {
  const { organizations, isLoading } = useOrg()

  if (isLoading) return <LoadingState className="min-h-svh" />
  if (organizations.length === 0) return <Navigate to="/new" replace />

  return <Outlet />
}

/**
 * Studio: organizations run their own events, door, promotions and revenue. Any signed-in person
 * can open an organization; Evently staff accounts are refused by the identity provider and the API.
 */
export function StudioApp() {
  return (
    <Routes>
      {/* Outside OrgProvider on purpose: no session exists yet, so it must not use the org context
          (it did, through <Page>, and every Studio sign-in ended on a blank callback page). */}
      <Route
        path="/auth/callback"
        element={
          <RouteErrorBoundary>
            <Suspense fallback={<LoadingState className="min-h-svh" />}>
              <AuthCallbackPage />
            </Suspense>
          </RouteErrorBoundary>
        }
      />
      <Route element={<RequireAuth />}>
        <Route
          element={
            <OrgProvider>
              <Outlet />
            </OrgProvider>
          }
        >
          <Route path="/new" element={<Page><OnboardingPage /></Page>} />
          <Route element={<RequireOrganization />}>
            <Route element={<StudioShell />}>
              <Route index element={<Page capability="View"><OverviewPage /></Page>} />
              <Route path="events" element={<Page capability="View"><EventsPage /></Page>} />
              <Route path="events/new" element={<Page capability="ManageEvents"><EventEditorPage /></Page>} />
              <Route path="events/:eventId" element={<Page capability="ManageEvents"><EventEditorPage /></Page>} />
              <Route path="door" element={<Page capability="CheckIn"><DoorPage /></Page>} />
              <Route path="promotions" element={<Page capability="ManagePromotions"><PromoCodesPage /></Page>} />
              <Route path="sales" element={<Page capability="ViewSales"><SalesPage /></Page>} />
              <Route path="payments" element={<Page capability="ViewSales"><PaymentsPage /></Page>} />
              <Route path="team" element={<Page capability="ManageMembers"><TeamPage /></Page>} />
              <Route path="activity" element={<Page capability="ManageMembers"><ActivityPage /></Page>} />
              <Route path="brand" element={<Page capability="ManageMembers"><BrandPage /></Page>} />
              <Route path="settings" element={<Page capability="ManageMembers"><SettingsPage /></Page>} />
              <Route path="legal" element={<Page capability="ViewSales"><LegalPage /></Page>} />
              <Route path="statements/:year" element={<Page capability="ViewSales"><StatementPage /></Page>} />
              <Route path="*" element={<Navigate to="/" replace />} />
            </Route>
          </Route>
        </Route>
      </Route>
    </Routes>
  )
}
