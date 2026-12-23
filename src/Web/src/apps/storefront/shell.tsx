import { useEffect, useState } from "react"
import { Link, NavLink, Outlet, useLocation, useNavigate } from "react-router"
import { useQuery } from "@tanstack/react-query"
import { ArrowUpRight, LogOut, Menu, Moon, ReceiptText, Send, Settings2, ShoppingBag, Sun, Ticket, Timer, UserRound, X } from "lucide-react"

import { cartApi } from "./features/cart"
import { Logo } from "@/shared/brand/logo"
import { Marquee, Star } from "@/shared/brand/marquee"
import { useI18n, type TranslationKey } from "@/shared/i18n"
import { LanguageSwitcher } from "@/shared/i18n/language-switcher"
import { useTheme } from "@/shared/theme"
import { Button } from "@/shared/ui/button"
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuLabel, DropdownMenuSeparator, DropdownMenuTrigger } from "@/shared/ui/dropdown-menu"
import { useAuthContext, usePermissions } from "@/shared/auth"
import { config } from "@/shared/lib/config"
import { cn } from "@/shared/lib/utils"
function ThemeToggle({ className }: { className?: string }) {
  const { theme, setTheme } = useTheme()
  const { t } = useI18n()
  const isDark = theme === "dark" || (theme === "system" && document.documentElement.classList.contains("dark"))

  return (
    <Button
      variant="ghost"
      size="icon-sm"
      aria-label={isDark ? t("common.switchToLight") : t("common.switchToDark")}
      onClick={() => setTheme(isDark ? "light" : "dark")}
      className={cn("rounded-md border border-transparent hover:border-border", className)}
    >
      <span key={String(isDark)} className="animate-pop flex">
        {isDark ? <Sun className="size-[18px]" /> : <Moon className="size-[18px]" />}
      </span>
    </Button>
  )
}

interface NavItem {
  to: string
  labelKey: TranslationKey
  end?: boolean
  auth?: boolean
  permission?: string
}

const primaryNav: NavItem[] = [
  { to: "/events", labelKey: "nav.events" },
  { to: "/organizers", labelKey: "nav.organizers" },
  { to: "/tickets", labelKey: "nav.myTickets", auth: true },
  { to: "/orders", labelKey: "nav.orders", auth: true }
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
  const { t } = useI18n()
  const navigate = useNavigate()

  if (!user) return null

  return (
    <DropdownMenu>
      <DropdownMenuTrigger asChild>
        <button
          type="button"
          aria-label={t("nav.accountMenu")}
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
          <Ticket /> {t("nav.myTickets")}
        </DropdownMenuItem>
        <DropdownMenuItem onSelect={() => navigate("/orders")}>
          <ReceiptText /> {t("nav.ordersAndPayments")}
        </DropdownMenuItem>
        <DropdownMenuItem onSelect={() => navigate("/waiting-list")}>
          <Timer /> {t("nav.waitingList")}
        </DropdownMenuItem>
        <DropdownMenuItem onSelect={() => navigate("/profile")}>
          <UserRound /> {t("nav.profile")}
        </DropdownMenuItem>
        <DropdownMenuItem onSelect={() => navigate("/transfers")}>
          <Send /> {t("nav.transfers")}
        </DropdownMenuItem>
        <DropdownMenuSeparator />
        {/* Selling happens in Studio: a separate app and sign-in, never mixed with buying. */}
        <DropdownMenuItem asChild>
          <a href={config.studioUrl} target="_blank" rel="noopener noreferrer">
            <Settings2 /> {t("nav.sellInStudio")} <ArrowUpRight className="ml-auto" />
          </a>
        </DropdownMenuItem>
        <DropdownMenuSeparator />
        <DropdownMenuItem variant="destructive" onSelect={() => void logout()}>
          <LogOut /> {t("common.signOut")}
        </DropdownMenuItem>
      </DropdownMenuContent>
    </DropdownMenu>
  )
}

function CartButton() {
  const { isAuthenticated } = useAuthContext()
  const { t } = useI18n()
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
      aria-label={count > 0 ? t("nav.cartWithCount", { count }) : t("nav.cart")}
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
  const { t } = useI18n()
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
      <div className="mx-auto flex h-16 max-w-[90rem] items-center gap-2 px-4 max-[359px]:gap-0 max-[359px]:px-2 sm:px-6 lg:px-10">
        <Link to="/" aria-label="Evently" className="shrink-0 sm:mr-6">
          <Logo />
        </Link>

        <nav aria-label={t("common.mainNav")} className="hidden items-center gap-1 lg:flex">
          {nav.map((item) => (
            <NavLink
              key={item.to}
              to={item.to}
              end={item.end}
              className={({ isActive }) =>
                cn(
                  "relative rounded-md px-3 py-2 text-sm font-semibold whitespace-nowrap transition-colors",
                  isActive ? "text-foreground after:absolute after:inset-x-3 after:-bottom-[1px] after:h-[3px] after:rounded-full after:bg-flare" : "text-muted-foreground hover:text-foreground"
                )
              }
            >
              {t(item.labelKey)}
            </NavLink>
          ))}
        </nav>

        <div className="ml-auto flex items-center gap-0.5 max-[359px]:gap-0 sm:gap-1.5">
          {/* A phone has no room for the two icons beside the language code once the cart and account are there. */}
          <LanguageSwitcher className="max-sm:px-2 max-sm:[&_svg]:hidden" />
          <ThemeToggle />
          <CartButton />
          {isAuthenticated ? (
            <AccountMenu />
          ) : (
            !isLoading && (
              <div className="ml-1 hidden items-center gap-2 sm:flex">
                <Button variant="ghost" size="sm" onClick={() => void login()}>
                  {t("common.signIn")}
                </Button>
                <Button variant="volt" size="sm" onClick={() => void register()}>
                  {t("common.joinFree")}
                </Button>
              </div>
            )
          )}
          <Button
            variant="ghost"
            size="icon"
            className="lg:hidden"
            aria-label={open ? t("common.closeMenu") : t("common.openMenu")}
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
        <nav aria-label={t("common.mobileNav")} className="flex flex-col px-4 pt-4 pb-10 sm:px-6">
          {[{ to: "/", labelKey: "nav.home" as TranslationKey, end: true }, ...nav].map((item, i) => (
            <NavLink
              key={item.to}
              to={item.to}
              end={item.end}
              tabIndex={open ? 0 : -1}
              className={({ isActive }) =>
                cn(
                  "flex items-center justify-between border-b-2 border-border py-4 font-display text-4xl leading-tight font-extrabold tracking-tight",
                  isActive && "text-flare",
                  open && "animate-rise"
                )
              }
              style={{ animationDelay: `${i * 40}ms` }}
            >
              {t(item.labelKey)}
              <ArrowUpRight className="size-7" />
            </NavLink>
          ))}
          {!isAuthenticated && !isLoading && (
            <div className="mt-8 grid grid-cols-2 gap-3">
              <Button variant="outline" size="lg" tabIndex={open ? 0 : -1} onClick={() => void login()}>
                {t("common.signIn")}
              </Button>
              <Button variant="volt" size="lg" tabIndex={open ? 0 : -1} onClick={() => void register()}>
                {t("common.joinFree")}
              </Button>
            </div>
          )}
        </nav>
      </div>
    </header>
  )
}

function Footer() {
  const { t } = useI18n()

  return (
    <footer className="mt-24 border-t-2 border-border-strong print:hidden">
      <Marquee className="border-b-2 border-border-strong bg-volt py-3 text-volt-ink" duration={30}>
        {[
          t("nav.marqueeDiscover"),
          t("nav.marqueeReserve"),
          t("nav.marqueePayIn15"),
          t("nav.marqueeScanIn"),
          t("nav.marqueeRepeat")
        ].map((word) => (
          <span key={word} className="flex items-center gap-6 px-6 font-display text-2xl leading-normal font-extrabold tracking-tight uppercase">
            {word} <Star className="size-4" />
          </span>
        ))}
      </Marquee>
      <div className="mx-auto grid max-w-[90rem] gap-10 px-4 py-12 sm:px-6 md:grid-cols-[1.4fr_1fr_1fr_1fr] lg:px-10">
        <div>
          <Logo />
          <p className="mt-4 max-w-xs text-sm leading-relaxed text-muted-foreground">
            {t("nav.footerTagline")}
          </p>
        </div>
        <FooterColumn
          title={t("nav.footerFans")}
          links={[
            { to: "/events", label: t("nav.browseEvents") },
            { to: "/tickets", label: t("nav.myTickets") },
            { to: "/waiting-list", label: t("nav.waitingList") }
          ]}
        />
        <FooterColumn
          title={t("nav.footerOrganizers")}
          links={[
            { to: "/organizers", label: t("nav.whyEvently") },
            { to: config.studioUrl, label: t("nav.openStudio"), external: true }
          ]}
        />
        <FooterColumn
          title={t("nav.footerAccount")}
          links={[
            { to: "/orders", label: t("nav.orders") },
            { to: "/payments", label: t("nav.payments") },
            { to: "/profile", label: t("nav.profile") }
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
  const { t } = useI18n()

  useEffect(() => {
    window.scrollTo({ top: 0 })
  }, [location.pathname])

  return (
    <div className="relative flex min-h-svh flex-col">
      <a href="#main" className="sr-only focus:not-sr-only focus:fixed focus:top-3 focus:left-3 focus:z-50 focus:rounded-md focus:bg-volt focus:px-3 focus:py-2 focus:text-volt-ink">
        {t("common.skipToContent")}
      </a>
      <Header />
      <main id="main" className={cn("flex-1", !bleed && "mx-auto w-full max-w-[90rem] px-4 py-8 sm:px-6 sm:py-10 lg:px-10")}>
        <Outlet />
      </main>
      <Footer />
    </div>
  )
}
