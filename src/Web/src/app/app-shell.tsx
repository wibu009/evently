import { useEffect, useState } from "react"
import { Link, NavLink, Outlet, useLocation, useNavigate } from "react-router"
import { useQuery } from "@tanstack/react-query"
import { ArrowUpRight, LogOut, Menu, Moon, ReceiptText, Send, Settings2, ShoppingBag, Sun, Ticket, Timer, UserRound, X } from "lucide-react"

import { cartApi } from "@/features/cart"
import { Logo } from "@/shared/brand/logo"
import { Marquee, Star } from "@/shared/brand/marquee"
import { useTheme } from "@/shared/theme"
import { Button } from "@/shared/ui/button"
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuLabel, DropdownMenuSeparator, DropdownMenuTrigger } from "@/shared/ui/dropdown-menu"
import { useAuthContext, usePermissions } from "@/features/auth"
import { config } from "@/shared/lib/config"
import { cn } from "@/shared/lib/utils"
function ThemeToggle({ className }: { className?: string }) {
  const { theme, setTheme } = useTheme()
  const isDark = theme === "dark" || (theme === "system" && document.documentElement.classList.contains("dark"))

  return (
    <Button
      variant="ghost"
      size="icon"
      aria-label={isDark ? "Switch to light theme" : "Switch to dark theme"}
      onClick={() => setTheme(isDark ? "light" : "dark")}
      className={className}
    >
      <span key={String(isDark)} className="animate-pop flex">
        {isDark ? <Sun className="size-[18px]" /> : <Moon className="size-[18px]" />}
      </span>
    </Button>
  )
}

interface NavItem {
  to: string
  label: string
  end?: boolean
  auth?: boolean
  permission?: string
}

const primaryNav: NavItem[] = [
  { to: "/events", label: "Events" },
  { to: "/organizers", label: "Organizers" },
  { to: "/tickets", label: "My tickets", auth: true },
  { to: "/orders", label: "Orders", auth: true }
]

function useVisibleNav() {
  const { isAuthenticated } = useAuthContext()
  const has = usePermissions()

  return primaryNav.filter((item) => (!item.auth || isAuthenticated) && (!item.permission || has(item.permission)))
}

function initialsOf(name: string) {
  const parts = name.trim().split(/\s+/)
  return ((parts[0]?.[0] ?? "") + (parts[1]?.[0] ?? "")).toUpperCase() || "•"
}

function AccountMenu() {
  const { user, logout } = useAuthContext()
  const navigate = useNavigate()

  if (!user) return null

  return (
    <DropdownMenu>
      <DropdownMenuTrigger asChild>
        <button
          type="button"
          aria-label="Account menu"
          className="press ml-1 flex size-10 items-center justify-center rounded-full border-2 border-border-strong bg-volt font-display text-sm font-extrabold text-volt-ink"
        >
          {initialsOf(user.name)}
        </button>
      </DropdownMenuTrigger>
      <DropdownMenuContent align="end" className="w-64 rounded-lg border-2 border-border-strong p-1.5 shadow-hard">
        <DropdownMenuLabel className="pb-2">
          <p className="truncate font-display text-base font-extrabold tracking-tight">{user.name}</p>
          <p className="truncate font-mono text-[11px] font-normal text-muted-foreground">{user.email}</p>
        </DropdownMenuLabel>
        <DropdownMenuSeparator />
        <DropdownMenuItem onSelect={() => navigate("/tickets")}>
          <Ticket /> My tickets
        </DropdownMenuItem>
        <DropdownMenuItem onSelect={() => navigate("/orders")}>
          <ReceiptText /> Orders & payments
        </DropdownMenuItem>
        <DropdownMenuItem onSelect={() => navigate("/waiting-list")}>
          <Timer /> Waiting list
        </DropdownMenuItem>
        <DropdownMenuItem onSelect={() => navigate("/profile")}>
          <UserRound /> Profile
        </DropdownMenuItem>
        <DropdownMenuItem onSelect={() => navigate("/transfers")}>
          <Send /> Transfers
        </DropdownMenuItem>
        <DropdownMenuSeparator />
        {/* Selling happens in Studio: a separate app and sign-in, never mixed with buying. */}
        <DropdownMenuItem asChild>
          <a href={config.studioUrl} target="_blank" rel="noreferrer">
            <Settings2 /> Sell tickets in Studio <ArrowUpRight className="ml-auto" />
          </a>
        </DropdownMenuItem>
        <DropdownMenuSeparator />
        <DropdownMenuItem variant="destructive" onSelect={() => void logout()}>
          <LogOut /> Sign out
        </DropdownMenuItem>
      </DropdownMenuContent>
    </DropdownMenu>
  )
}

function CartButton() {
  const { isAuthenticated } = useAuthContext()
  const has = usePermissions()

  const cartQuery = useQuery({
    queryKey: ["cart"],
    queryFn: ({ signal }) => cartApi.get(signal),
    enabled: isAuthenticated && has("carts:read")
  })

  if (!isAuthenticated) return null

  const count = cartQuery.data?.items.reduce((sum, item) => sum + item.quantity, 0) ?? 0

  return (
    <NavLink
      to="/cart"
      aria-label={count > 0 ? `Cart, ${count} tickets` : "Cart"}
      className={({ isActive }) =>
        cn("relative flex size-10 items-center justify-center rounded-md transition-colors hover:bg-secondary", isActive && "bg-secondary")
      }
    >
      <ShoppingBag className="size-[18px]" />
      {count > 0 && (
        <span
          key={count}
          className="animate-pop absolute -top-0.5 -right-0.5 flex h-5 min-w-5 items-center justify-center rounded-full border-2 border-background bg-flare px-1 font-mono text-[10px] font-bold text-ink tabular-nums"
        >
          {count > 99 ? "99+" : count}
        </span>
      )}
    </NavLink>
  )
}

function Header() {
  const { isAuthenticated, isLoading, login, register } = useAuthContext()
  const nav = useVisibleNav()
  const location = useLocation()
  const [open, setOpen] = useState(false)
  const [scrolled, setScrolled] = useState(false)

  useEffect(() => setOpen(false), [location.pathname])

  useEffect(() => {
    const onScroll = () => setScrolled(window.scrollY > 8)
    onScroll()
    window.addEventListener("scroll", onScroll, { passive: true })
    return () => window.removeEventListener("scroll", onScroll)
  }, [])

  useEffect(() => {
    document.body.style.overflow = open ? "hidden" : ""
    return () => {
      document.body.style.overflow = ""
    }
  }, [open])

  return (
    <header className={cn("sticky top-0 z-40 transition-[background,border-color] duration-300 print:hidden", scrolled || open ? "glass border-b-2 border-border-strong" : "border-b-2 border-transparent")}>
      <div className="mx-auto flex h-16 max-w-[90rem] items-center gap-2 px-4 sm:px-6 lg:px-10">
        <Link to="/" aria-label="Evently home" className="mr-3 shrink-0 sm:mr-6">
          <Logo />
        </Link>

        <nav aria-label="Main" className="hidden items-center gap-1 lg:flex">
          {nav.map((item) => (
            <NavLink
              key={item.to}
              to={item.to}
              end={item.end}
              className={({ isActive }) =>
                cn(
                  "relative rounded-md px-3 py-2 text-sm font-semibold transition-colors",
                  isActive ? "text-foreground after:absolute after:inset-x-3 after:-bottom-[1px] after:h-[3px] after:rounded-full after:bg-flare" : "text-muted-foreground hover:text-foreground"
                )
              }
            >
              {item.label}
            </NavLink>
          ))}
        </nav>

        <div className="ml-auto flex items-center gap-1">
          <ThemeToggle />
          <CartButton />
          {isAuthenticated ? (
            <AccountMenu />
          ) : (
            !isLoading && (
              <div className="ml-1 hidden items-center gap-2 sm:flex">
                <Button variant="ghost" size="sm" onClick={() => void login()}>
                  Sign in
                </Button>
                <Button variant="volt" size="sm" onClick={() => void register()}>
                  Join free
                </Button>
              </div>
            )
          )}
          <Button
            variant="ghost"
            size="icon"
            className="lg:hidden"
            aria-label={open ? "Close menu" : "Open menu"}
            aria-expanded={open}
            onClick={() => setOpen((v) => !v)}
          >
            {open ? <X className="size-5" /> : <Menu className="size-5" />}
          </Button>
        </div>
      </div>

      {/* mobile sheet */}
      <div
        className={cn(
          "fixed inset-x-0 top-16 bottom-0 z-40 overflow-y-auto bg-background transition-[opacity,transform] duration-300 lg:hidden",
          open ? "translate-y-0 opacity-100" : "pointer-events-none -translate-y-3 opacity-0"
        )}
        aria-hidden={!open}
      >
        <nav aria-label="Mobile" className="flex flex-col px-4 pt-4 pb-10 sm:px-6">
          {[{ to: "/", label: "Home", end: true } as NavItem, ...nav].map((item, i) => (
            <NavLink
              key={item.to}
              to={item.to}
              end={item.end}
              tabIndex={open ? 0 : -1}
              className={({ isActive }) =>
                cn(
                  "flex items-center justify-between border-b-2 border-border py-4 font-display text-4xl font-extrabold tracking-tight",
                  isActive && "text-flare",
                  open && "animate-rise"
                )
              }
              style={{ animationDelay: `${i * 40}ms` }}
            >
              {item.label}
              <ArrowUpRight className="size-7" />
            </NavLink>
          ))}
          {!isAuthenticated && !isLoading && (
            <div className="mt-8 grid grid-cols-2 gap-3">
              <Button variant="outline" size="lg" tabIndex={open ? 0 : -1} onClick={() => void login()}>
                Sign in
              </Button>
              <Button variant="volt" size="lg" tabIndex={open ? 0 : -1} onClick={() => void register()}>
                Join free
              </Button>
            </div>
          )}
        </nav>
      </div>
    </header>
  )
}

function Footer() {
  return (
    <footer className="mt-24 border-t-2 border-border-strong print:hidden">
      <Marquee className="border-b-2 border-border-strong bg-volt py-3 text-volt-ink" duration={30}>
        {["Discover", "Reserve", "Pay in 15", "Scan in", "Repeat"].map((word) => (
          <span key={word} className="flex items-center gap-6 px-6 font-display text-2xl font-extrabold tracking-tight uppercase">
            {word} <Star className="size-4" />
          </span>
        ))}
      </Marquee>
      <div className="mx-auto grid max-w-[90rem] gap-10 px-4 py-12 sm:px-6 md:grid-cols-[1.4fr_1fr_1fr_1fr] lg:px-10">
        <div>
          <Logo />
          <p className="mt-4 max-w-xs text-sm leading-relaxed text-muted-foreground">
            Tickets for the nights you’ll talk about. Built for fans at the front and the crew at the door.
          </p>
        </div>
        <FooterColumn
          title="Fans"
          links={[
            { to: "/events", label: "Browse events" },
            { to: "/tickets", label: "My tickets" },
            { to: "/waiting-list", label: "Waiting list" }
          ]}
        />
        <FooterColumn
          title="Organizers"
          links={[
            { to: "/organizers", label: "Why Evently" },
            { to: config.studioUrl, label: "Open Studio ↗", external: true }
          ]}
        />
        <FooterColumn
          title="Account"
          links={[
            { to: "/orders", label: "Orders" },
            { to: "/payments", label: "Payments" },
            { to: "/profile", label: "Profile" }
          ]}
        />
      </div>
      <div className="overflow-hidden border-t-2 border-border-strong">
        <p aria-hidden className="mx-auto max-w-[90rem] translate-y-[18%] px-2 text-center font-display text-[22vw] leading-[0.8] font-extrabold tracking-[-0.06em] text-foreground/[0.07] select-none lg:text-[17rem]">
          evently
        </p>
      </div>
    </footer>
  )
}

function FooterColumn({ title, links }: { title: string; links: { to: string; label: string; external?: boolean }[] }) {
  return (
    <div>
      <p className="label-micro">{title}</p>
      <ul className="mt-4 space-y-2.5">
        {links.map((link) => (
          <li key={link.to}>
            {link.external ? (
              <a href={link.to} className="text-sm font-medium decoration-flare decoration-2 underline-offset-4 hover:underline">
                {link.label}
              </a>
            ) : (
              <Link to={link.to} className="text-sm font-medium decoration-flare decoration-2 underline-offset-4 hover:underline">
                {link.label}
              </Link>
            )}
          </li>
        ))}
      </ul>
    </div>
  )
}

/** Shell for every storefront page. `bleed` pages (landing) manage their own width. */
export function AppShell({ bleed = false }: { bleed?: boolean }) {
  const location = useLocation()

  useEffect(() => {
    window.scrollTo({ top: 0 })
  }, [location.pathname])

  return (
    <div className="relative flex min-h-svh flex-col">
      <a href="#main" className="sr-only focus:not-sr-only focus:fixed focus:top-3 focus:left-3 focus:z-50 focus:rounded-md focus:bg-volt focus:px-3 focus:py-2 focus:text-volt-ink">
        Skip to content
      </a>
      <Header />
      <main id="main" className={cn("flex-1", !bleed && "mx-auto w-full max-w-[90rem] px-4 py-8 sm:px-6 sm:py-10 lg:px-10")}>
        <Outlet />
      </main>
      <Footer />
    </div>
  )
}
