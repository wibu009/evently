import { useEffect, useState } from "react"
import { Link, NavLink, Outlet, useLocation } from "react-router"
import {
  Activity,
  BadgeCheck,
  CalendarDays,
  ChevronsUpDown,
  CircleDollarSign,
  CreditCard,
  Gauge,
  LogOut,
  Menu,
  Moon,
  Palette,
  Plus,
  Scale,
  ScanLine,
  Settings,
  ShieldAlert,
  Store,
  Sun,
  TicketPercent,
  Users,
  X
} from "lucide-react"

import { useAuthContext } from "@/shared/auth"
import { LogoMark } from "@/shared/brand/logo"
import { useI18n, type TranslationKey } from "@/shared/i18n"
import { LanguageSwitcher } from "@/shared/i18n/language-switcher"
import { config } from "@/shared/lib/config"
import { cn } from "@/shared/lib/utils"
import { useTheme } from "@/shared/theme"
import { Button } from "@/shared/ui/button"
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuLabel, DropdownMenuSeparator, DropdownMenuTrigger } from "@/shared/ui/dropdown-menu"
import { useOrg } from "./shared/org-context"
import type { OrgCapability } from "./shared/types"

const sections: { to: string; labelKey: TranslationKey; icon: typeof Gauge; capability: OrgCapability; end?: boolean }[] = [
  { to: "/", labelKey: "studio.nav.overview", icon: Gauge, capability: "View", end: true },
  { to: "/events", labelKey: "studio.nav.events", icon: CalendarDays, capability: "View" },
  { to: "/door", labelKey: "studio.nav.door", icon: ScanLine, capability: "CheckIn" },
  { to: "/promotions", labelKey: "studio.nav.promotions", icon: TicketPercent, capability: "ManagePromotions" },
  { to: "/sales", labelKey: "studio.nav.sales", icon: CircleDollarSign, capability: "ViewSales" },
  { to: "/payments", labelKey: "studio.nav.payments", icon: CreditCard, capability: "ViewSales" },
  { to: "/legal", labelKey: "studio.nav.legal", icon: Scale, capability: "ViewSales" },
  { to: "/team", labelKey: "studio.nav.team", icon: Users, capability: "ManageMembers" },
  { to: "/activity", labelKey: "studio.nav.activity", icon: Activity, capability: "ManageMembers" },
  { to: "/brand", labelKey: "studio.nav.brand", icon: Palette, capability: "ManageMembers" },
  { to: "/settings", labelKey: "studio.nav.settings", icon: Settings, capability: "ManageMembers" }
]

function OrgSwitcher() {
  const { organizations, current, select } = useOrg()
  const { t } = useI18n()

  return (
    <DropdownMenu>
      <DropdownMenuTrigger asChild>
        <button type="button" className="flex w-full items-center gap-3 rounded-md border-2 border-paper/15 px-3 py-2.5 text-left hover:border-paper/40">
          <span className="flex size-8 shrink-0 items-center justify-center rounded-md bg-volt font-display text-sm font-extrabold text-volt-ink">
            {current?.name.slice(0, 2).toUpperCase() ?? "—"}
          </span>
          <span className="min-w-0 flex-1">
            {/* Up to two lines: "Evently Demo Promotions" was cut to "Evently Demo Promo" and lost its verified mark. */}
            <span className="flex items-start gap-1 text-sm leading-snug font-bold">
              <span className="line-clamp-2 min-w-0 [overflow-wrap:anywhere]">{current?.name ?? t("studio.organizationFallback")}</span>
              {current?.status === "Verified" && <BadgeCheck className="mt-0.5 size-3.5 shrink-0 text-sky" aria-label={t("status.Verified")} />}
            </span>
            <span className="block truncate font-mono text-[10px] text-paper/50 uppercase">{current && t(`studio.team.role.${current.myRole}`)}</span>
          </span>
          <ChevronsUpDown className="size-4 shrink-0 text-paper/50" />
        </button>
      </DropdownMenuTrigger>
      <DropdownMenuContent align="start" className="w-64">
        <DropdownMenuLabel>{t("studio.yourOrganizations")}</DropdownMenuLabel>
        {organizations.map((org) => (
          <DropdownMenuItem key={org.id} onSelect={() => select(org.id)} className={cn(org.id === current?.id && "font-bold")}>
            {org.name}
            <span className="ml-auto font-mono text-[10px] text-muted-foreground uppercase">{t(`studio.team.role.${org.role}`)}</span>
          </DropdownMenuItem>
        ))}
        <DropdownMenuSeparator />
        <DropdownMenuItem asChild>
          <Link to="/new">
            <Plus /> {t("studio.newOrganization")}
          </Link>
        </DropdownMenuItem>
      </DropdownMenuContent>
    </DropdownMenu>
  )
}

function SideNav({ onNavigate }: { onNavigate?: () => void }) {
  const { can } = useOrg()
  const { t } = useI18n()

  return (
    <nav aria-label={t("studio.subtitle")} className="flex flex-col gap-1">
      {sections
        .filter((s) => can(s.capability))
        .map((section) => (
          <NavLink
            key={section.to}
            to={section.to}
            end={section.end}
            onClick={onNavigate}
            className={({ isActive }) =>
              cn(
                "flex items-center gap-3 rounded-md border-2 px-3 py-2.5 text-sm font-semibold transition-colors",
                isActive ? "border-volt bg-volt text-volt-ink" : "border-transparent text-paper/70 hover:border-paper/20 hover:text-paper"
              )
            }
          >
            <section.icon className="size-4" />
            {t(section.labelKey)}
          </NavLink>
        ))}
    </nav>
  )
}

/** Paid tickets wait for the seller of record (legal details + accepted agreement). */
function SellerBanner() {
  const { current, can } = useOrg()
  const { t } = useI18n()
  const location = useLocation()
  if (!current || current.canSellPaidTickets || location.pathname.startsWith("/legal")) return null

  return (
    <div role="status" className="mb-8 flex flex-wrap items-start gap-3 rounded-lg border-2 border-flare/70 print:hidden bg-flare/10 px-5 py-4 text-sm">
      <Scale className="mt-0.5 size-5 shrink-0 text-flare" />
      <p className="min-w-0 flex-1">
        <strong>{t("studio.banners.paidOnHoldStrong")}</strong> {t("studio.banners.paidOnHoldBody")}
      </p>
      {can("ViewSales") && (
        <Button asChild size="sm" variant="outline">
          <Link to="/legal">{t("studio.banners.openLegalTax")}</Link>
        </Button>
      )}
    </div>
  )
}

function StatusBanner() {
  const { current } = useOrg()
  const { t } = useI18n()
  if (!current || current.status === "Verified") return null

  if (current.status === "Suspended") {
    return (
      <div role="alert" className="mb-8 flex items-start gap-3 rounded-lg border-2 border-destructive bg-destructive/10 px-5 py-4 text-sm">
        <ShieldAlert className="mt-0.5 size-5 shrink-0 text-destructive" />
        <p>
          <strong>{t("studio.banners.salesPausedStrong")}</strong> {t("studio.banners.salesPausedBody")}
        </p>
      </div>
    )
  }

  return (
    <div className="mb-8 flex items-start gap-3 rounded-lg border-2 border-border-strong bg-muted px-5 py-4 text-sm">
      <BadgeCheck className="mt-0.5 size-5 shrink-0 text-sky" />
      <p>
        <strong>{t("studio.banners.notVerifiedStrong")}</strong> {t("studio.banners.notVerifiedBody")}
      </p>
    </div>
  )
}

/** Studio chrome: a dark rail that is unmistakably not the storefront. */
export function StudioShell() {
  const { user, logout } = useAuthContext()
  const { can } = useOrg()
  const { t } = useI18n()
  const { theme, setTheme } = useTheme()
  const location = useLocation()
  const [open, setOpen] = useState(false)
  const isDark = theme !== "light"

  useEffect(() => setOpen(false), [location.pathname])

  const rail = (
    <div className="flex h-full flex-col gap-5 p-4">
      <Link to="/" className="flex items-center gap-2.5 px-1">
        <LogoMark className="h-7" />
        <span className="leading-none">
          <span className="block font-display text-lg font-extrabold tracking-tight">evently</span>
          <span className="font-mono text-[9px] font-semibold tracking-[0.3em] text-volt uppercase">{t("studio.subtitle")}</span>
        </span>
      </Link>

      <OrgSwitcher />

      {can("ManageEvents") && (
        <Button asChild variant="volt" size="sm" className="w-full">
          <Link to="/events/new">
            <Plus /> {t("studio.newEvent")}
          </Link>
        </Button>
      )}

      <SideNav onNavigate={() => setOpen(false)} />

      <div className="mt-auto space-y-3 border-t border-paper/15 pt-4">
        <a href={config.storefrontUrl} className="flex items-center gap-2 px-1 text-xs font-semibold text-paper/60 hover:text-paper">
          <Store className="size-3.5" /> {t("studio.viewStorefront")}
        </a>
        <div className="flex items-center justify-between gap-2 px-1">
          <div className="min-w-0">
            <p className="truncate text-sm font-semibold">{user?.name}</p>
            <p className="truncate font-mono text-[10px] text-paper/50">{user?.email}</p>
          </div>
          <div className="flex shrink-0 items-center gap-1">
            <LanguageSwitcher variant="rail" />
            <Button variant="ghost" size="icon-sm" className="size-8 rounded-md text-paper hover:bg-paper/10" aria-label={t("common.toggleTheme")} onClick={() => setTheme(isDark ? "light" : "dark")}>
              {isDark ? <Sun /> : <Moon />}
            </Button>
            <Button variant="ghost" size="icon-sm" className="size-8 rounded-md text-paper hover:bg-paper/10" aria-label={t("common.signOut")} onClick={() => void logout()}>
              <LogOut />
            </Button>
          </div>
        </div>
      </div>
    </div>
  )

  return (
    <div className="min-h-svh lg:grid lg:grid-cols-[17rem_1fr] print:block">
      <aside className="sticky top-0 hidden h-svh overflow-y-auto border-r-2 border-ink bg-ink text-paper lg:block print:hidden">{rail}</aside>

      <header className="sticky top-0 z-40 flex h-14 items-center justify-between border-b-2 border-border-strong bg-ink px-4 text-paper lg:hidden print:hidden">
        <span className="flex items-center gap-2">
          <LogoMark className="h-6" />
          <span className="font-mono text-[10px] font-semibold tracking-[0.3em] text-volt uppercase">{t("studio.subtitle")}</span>
        </span>
        <div className="flex items-center gap-1">
          <LanguageSwitcher variant="rail" />
          <Button variant="ghost" size="icon" className="text-paper hover:bg-paper/10" aria-label={open ? t("common.closeMenu") : t("common.openMenu")} onClick={() => setOpen((v) => !v)}>
            {open ? <X /> : <Menu />}
          </Button>
        </div>
      </header>
      {open && <div className="fixed inset-x-0 top-14 bottom-0 z-40 overflow-y-auto bg-ink text-paper lg:hidden">{rail}</div>}

      <main className="min-w-0 px-4 py-8 sm:px-8 lg:px-12 lg:py-10">
        <StatusBanner />
        <SellerBanner />
        <Outlet />
      </main>
    </div>
  )
}
