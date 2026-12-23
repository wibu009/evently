import { lazy, Suspense, useEffect, useState } from "react"
import { NavLink, Outlet, Route, Routes, useLocation } from "react-router"
import { Building2, CircleDollarSign, FolderKanban, KeyRound, LogOut, Menu, ShieldAlert, ShieldCheck, X } from "lucide-react"

import { RouteErrorBoundary } from "@/shared/components/error-boundary"
import { RequireAuth, useAuthContext } from "@/shared/auth"
import { LogoMark } from "@/shared/brand/logo"
import { LoadingState } from "@/shared/components/states"
import { useI18n, type TranslationKey } from "@/shared/i18n"
import { LanguageSwitcher } from "@/shared/i18n/language-switcher"
import { Button } from "@/shared/ui/button"
import { cn } from "@/shared/lib/utils"

const page = <T extends Record<string, React.ComponentType>>(loader: () => Promise<T>, name: keyof T) =>
  lazy(() => loader().then((m) => ({ default: m[name] as React.ComponentType })))

const AuthCallbackPage = page(() => import("@/shared/auth/pages/auth-callback.page"), "AuthCallbackPage")
const OrganizationsPage = page(() => import("./features/organizations/organizations.page"), "OrganizationsPage")
const RevenuePage = page(() => import("./features/revenue/revenue.page"), "RevenuePage")
const CategoriesPage = page(() => import("./features/categories/categories.page"), "CategoriesPage")
const ModerationPage = page(() => import("./features/moderation/moderation.page"), "ModerationPage")
const SecurityPage = page(() => import("./features/security/security.page"), "SecurityPage")

const nav: { to: string; labelKey: TranslationKey; icon: typeof Building2; end?: boolean }[] = [
  { to: "/", labelKey: "console.nav.organizations", icon: Building2, end: true },
  { to: "/moderation", labelKey: "console.nav.moderation", icon: ShieldAlert },
  { to: "/revenue", labelKey: "console.nav.revenue", icon: CircleDollarSign },
  { to: "/categories", labelKey: "console.nav.categories", icon: FolderKanban },
  { to: "/security", labelKey: "console.nav.security", icon: KeyRound }
]

function Page({ children }: { children: React.ReactNode }) {
  return (
    <RouteErrorBoundary>
      <Suspense fallback={<LoadingState className="min-h-[50svh]" />}>{children}</Suspense>
    </RouteErrorBoundary>
  )
}

/**
 * Console chrome. Deliberately different from Studio and the storefront (sky accent, "STAFF" label)
 * so nobody confuses where they are. Access is enforced by Keycloak (staff-only client) and the API.
 */
function ConsoleShell() {
  const { user, logout } = useAuthContext()
  const { t } = useI18n()
  const location = useLocation()
  const [open, setOpen] = useState(false)
  useEffect(() => setOpen(false), [location.pathname])

  const rail = (
    <div className="flex h-full flex-col gap-6 p-4">
      <div className="flex items-center gap-2.5 px-1">
        <LogoMark className="h-7" />
        <span className="leading-none">
          <span className="block font-display text-lg font-extrabold tracking-tight">evently</span>
          <span className="font-mono text-[9px] font-semibold tracking-[0.3em] text-sky uppercase">{t("console.subtitle")}</span>
        </span>
      </div>
      <nav aria-label={t("console.subtitle")} className="flex flex-col gap-1">
        {nav.map((item) => (
          <NavLink
            key={item.to}
            to={item.to}
            end={item.end}
            className={({ isActive }) =>
              cn(
                "flex items-center gap-3 rounded-md border-2 px-3 py-2.5 text-sm font-semibold",
                isActive ? "border-sky bg-sky text-ink" : "border-transparent text-paper/70 hover:border-paper/20 hover:text-paper"
              )
            }
          >
            <item.icon className="size-4" /> {t(item.labelKey)}
          </NavLink>
        ))}
      </nav>
      <div className="mt-auto space-y-3 border-t border-paper/15 pt-4">
        <p className="flex items-center gap-2 px-1 text-xs text-paper/60">
          <ShieldCheck className="size-3.5 text-sky" /> {t("console.auditedNotice")}
        </p>
        <div className="flex items-center justify-between gap-2 px-1">
          <p className="min-w-0 truncate font-mono text-[11px] text-paper/70">{user?.email}</p>
          <div className="flex shrink-0 items-center gap-1">
            <LanguageSwitcher variant="rail" />
            <Button variant="ghost" size="icon-sm" className="size-8 rounded-md text-paper hover:bg-paper/10" aria-label={t("common.signOut")} onClick={() => void logout()}>
              <LogOut />
            </Button>
          </div>
        </div>
      </div>
    </div>
  )

  return (
    <div className="min-h-svh lg:grid lg:grid-cols-[16rem_1fr]">
      <aside className="sticky top-0 hidden h-svh border-r-2 border-ink bg-[#0c1424] text-paper lg:block">{rail}</aside>
      <header className="sticky top-0 z-40 flex h-14 items-center justify-between bg-[#0c1424] px-4 text-paper lg:hidden">
        <span className="font-mono text-[10px] font-semibold tracking-[0.3em] text-sky uppercase">{t("console.subtitle")}</span>
        <div className="flex items-center gap-1">
          <LanguageSwitcher variant="rail" />
          <Button variant="ghost" size="icon" className="text-paper hover:bg-paper/10" aria-label={open ? t("common.closeMenu") : t("common.openMenu")} onClick={() => setOpen((v) => !v)}>
            {open ? <X /> : <Menu />}
          </Button>
        </div>
      </header>
      {open && <div className="fixed inset-x-0 top-14 bottom-0 z-40 bg-[#0c1424] text-paper lg:hidden">{rail}</div>}
      <main className="min-w-0 px-4 py-8 sm:px-8 lg:px-12 lg:py-10">
        <Outlet />
      </main>
    </div>
  )
}

export function ConsoleApp() {
  return (
    <Routes>
      <Route path="/auth/callback" element={<Page><AuthCallbackPage /></Page>} />
      <Route element={<RequireAuth />}>
        <Route element={<ConsoleShell />}>
          <Route index element={<Page><OrganizationsPage /></Page>} />
          <Route path="moderation" element={<Page><ModerationPage /></Page>} />
          <Route path="revenue" element={<Page><RevenuePage /></Page>} />
          <Route path="categories" element={<Page><CategoriesPage /></Page>} />
          <Route path="security" element={<Page><SecurityPage /></Page>} />
          <Route path="*" element={<Page><OrganizationsPage /></Page>} />
        </Route>
      </Route>
    </Routes>
  )
}
