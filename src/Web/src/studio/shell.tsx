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

import { useAuthContext } from "@/features/auth"
import { LogoMark } from "@/shared/brand/logo"
import { config } from "@/shared/lib/config"
import { cn } from "@/shared/lib/utils"
import { useTheme } from "@/shared/theme"
import { Button } from "@/shared/ui/button"
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuLabel, DropdownMenuSeparator, DropdownMenuTrigger } from "@/shared/ui/dropdown-menu"
import { useOrg } from "./org-context"
import type { OrgCapability } from "./types"

const sections: { to: string; label: string; icon: typeof Gauge; capability: OrgCapability; end?: boolean }[] = [
  { to: "/", label: "Overview", icon: Gauge, capability: "View", end: true },
  { to: "/events", label: "Events", icon: CalendarDays, capability: "View" },
  { to: "/door", label: "Door", icon: ScanLine, capability: "CheckIn" },
  { to: "/promotions", label: "Promo codes", icon: TicketPercent, capability: "ManagePromotions" },
  { to: "/sales", label: "Sales & payouts", icon: CircleDollarSign, capability: "ViewSales" },
  { to: "/payments", label: "Payments", icon: CreditCard, capability: "ViewSales" },
  { to: "/legal", label: "Legal & tax", icon: Scale, capability: "ViewSales" },
  { to: "/team", label: "Team", icon: Users, capability: "ManageMembers" },
  { to: "/activity", label: "Activity log", icon: Activity, capability: "ManageMembers" },
  { to: "/settings", label: "Settings", icon: Settings, capability: "ManageMembers" }
]

function OrgSwitcher() {
  const { organizations, current, select } = useOrg()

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
              <span className="line-clamp-2 min-w-0 [overflow-wrap:anywhere]">{current?.name ?? "Organization"}</span>
              {current?.status === "Verified" && <BadgeCheck className="mt-0.5 size-3.5 shrink-0 text-sky" aria-label="Verified" />}
            </span>
            <span className="block truncate font-mono text-[10px] text-paper/50 uppercase">{current?.myRole}</span>
          </span>
          <ChevronsUpDown className="size-4 shrink-0 text-paper/50" />
        </button>
      </DropdownMenuTrigger>
      <DropdownMenuContent align="start" className="w-64">
        <DropdownMenuLabel>Your organizations</DropdownMenuLabel>
        {organizations.map((org) => (
          <DropdownMenuItem key={org.id} onSelect={() => select(org.id)} className={cn(org.id === current?.id && "font-bold")}>
            {org.name}
            <span className="ml-auto font-mono text-[10px] text-muted-foreground uppercase">{org.role}</span>
          </DropdownMenuItem>
        ))}
        <DropdownMenuSeparator />
        <DropdownMenuItem asChild>
          <Link to="/new">
            <Plus /> New organization
          </Link>
        </DropdownMenuItem>
      </DropdownMenuContent>
    </DropdownMenu>
  )
}

function SideNav({ onNavigate }: { onNavigate?: () => void }) {
  const { can } = useOrg()

  return (
    <nav aria-label="Studio" className="flex flex-col gap-1">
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
            {section.label}
          </NavLink>
        ))}
    </nav>
  )
}

/** Paid tickets wait for the seller of record (legal details + accepted agreement). */
function SellerBanner() {
  const { current, can } = useOrg()
  const location = useLocation()
  if (!current || current.canSellPaidTickets || location.pathname.startsWith("/legal")) return null

  return (
    <div role="status" className="mb-8 flex flex-wrap items-start gap-3 rounded-lg border-2 border-flare/70 print:hidden bg-flare/10 px-5 py-4 text-sm">
      <Scale className="mt-0.5 size-5 shrink-0 text-flare" />
      <p className="min-w-0 flex-1">
        <strong>Paid tickets are on hold.</strong> You are the legal seller of your tickets: add the seller's details and accept the seller agreement
        before publishing paid events. Free browsing, drafts and editing work as usual.
      </p>
      {can("ViewSales") && (
        <Button asChild size="sm" variant="outline">
          <Link to="/legal">Open Legal &amp; tax</Link>
        </Button>
      )}
    </div>
  )
}

function StatusBanner() {
  const { current } = useOrg()
  if (!current || current.status === "Verified") return null

  if (current.status === "Suspended") {
    return (
      <div role="alert" className="mb-8 flex items-start gap-3 rounded-lg border-2 border-destructive bg-destructive/10 px-5 py-4 text-sm">
        <ShieldAlert className="mt-0.5 size-5 shrink-0 text-destructive" />
        <p>
          <strong>Sales are paused.</strong> Evently suspended this organization — you can still look around, and tickets already sold stay valid at the
          door. Contact support to resolve it.
        </p>
      </div>
    )
  }

  return (
    <div className="mb-8 flex items-start gap-3 rounded-lg border-2 border-border-strong bg-muted px-5 py-4 text-sm">
      <BadgeCheck className="mt-0.5 size-5 shrink-0 text-sky" />
      <p>
        <strong>Not verified yet.</strong> Until Evently verifies you, you can have up to 3 events on sale with up to 500 tickets each. Everything else works.
      </p>
    </div>
  )
}

/** Studio chrome: a dark rail that is unmistakably not the storefront. */
export function StudioShell() {
  const { user, logout } = useAuthContext()
  const { can } = useOrg()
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
          <span className="font-mono text-[9px] font-semibold tracking-[0.3em] text-volt uppercase">Studio</span>
        </span>
      </Link>

      <OrgSwitcher />

      {can("ManageEvents") && (
        <Button asChild variant="volt" size="sm" className="w-full">
          <Link to="/events/new">
            <Plus /> New event
          </Link>
        </Button>
      )}

      <SideNav onNavigate={() => setOpen(false)} />

      <div className="mt-auto space-y-3 border-t border-paper/15 pt-4">
        <a href={config.storefrontUrl} className="flex items-center gap-2 px-1 text-xs font-semibold text-paper/60 hover:text-paper">
          <Store className="size-3.5" /> View storefront ↗
        </a>
        <div className="flex items-center justify-between gap-2 px-1">
          <div className="min-w-0">
            <p className="truncate text-sm font-semibold">{user?.name}</p>
            <p className="truncate font-mono text-[10px] text-paper/50">{user?.email}</p>
          </div>
          <div className="flex shrink-0">
            <Button variant="ghost" size="icon-sm" className="text-paper hover:bg-paper/10" aria-label="Toggle theme" onClick={() => setTheme(isDark ? "light" : "dark")}>
              {isDark ? <Sun /> : <Moon />}
            </Button>
            <Button variant="ghost" size="icon-sm" className="text-paper hover:bg-paper/10" aria-label="Sign out" onClick={() => void logout()}>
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
          <span className="font-mono text-[10px] font-semibold tracking-[0.3em] text-volt uppercase">Studio</span>
        </span>
        <Button variant="ghost" size="icon" className="text-paper hover:bg-paper/10" aria-label={open ? "Close menu" : "Open menu"} onClick={() => setOpen((v) => !v)}>
          {open ? <X /> : <Menu />}
        </Button>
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
