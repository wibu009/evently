import { Check, ChevronDown, Globe } from "lucide-react"

import { useI18n } from "./index"
import { Button } from "@/shared/ui/button"
import { DropdownMenu, DropdownMenuContent, DropdownMenuItem, DropdownMenuLabel, DropdownMenuTrigger } from "@/shared/ui/dropdown-menu"
import { cn } from "@/shared/lib/utils"

export function LanguageSwitcher({
  variant = "default",
  className
}: {
  variant?: "default" | "rail"
  className?: string
}) {
  const { locale, meta, locales, setLocale, t } = useI18n()

  return (
    <DropdownMenu>
      <DropdownMenuTrigger asChild>
        <Button
          type="button"
          variant="ghost"
          size="sm"
          aria-label={t("common.language")}
          className={cn(
            "group rounded-md border px-2 font-mono text-[11px] leading-none font-bold tracking-wider uppercase transition-colors",
            variant === "rail"
              ? "h-8 gap-1 border-paper/15 bg-paper/[0.06] text-paper/85 hover:border-paper/40 hover:bg-paper/12 hover:text-paper data-[state=open]:border-paper/40 data-[state=open]:bg-paper/15 data-[state=open]:text-paper"
              : "h-9 gap-1.5 border-border bg-secondary/50 px-2.5 text-foreground hover:border-border-strong hover:bg-secondary data-[state=open]:border-border-strong data-[state=open]:bg-secondary",
            className
          )}
        >
          <Globe className="size-3.5 shrink-0 opacity-75" aria-hidden="true" />
          <span>{meta.shortLabel}</span>
          <ChevronDown className="size-3 shrink-0 opacity-65 transition-transform duration-150 group-data-[state=open]:rotate-180" aria-hidden="true" />
        </Button>
      </DropdownMenuTrigger>
      <DropdownMenuContent align="end" sideOffset={6} className="w-52 rounded-lg border-2 border-border-strong bg-popover p-1.5 shadow-hard">
        <DropdownMenuLabel className="px-2.5 pt-1 pb-1.5 font-mono text-[10px] font-semibold tracking-[0.16em] text-muted-foreground uppercase">
          {t("common.language")}
        </DropdownMenuLabel>
        {locales.map((item) => {
          const isActive = item.code === locale
          return (
            <DropdownMenuItem
              key={item.code}
              onSelect={() => setLocale(item.code)}
              className={cn(
                "flex cursor-pointer items-center gap-2.5 rounded-md px-2 py-2 text-sm transition-colors",
                isActive && "bg-secondary/80 font-semibold text-foreground"
              )}
            >
              <span
                aria-hidden="true"
                className={cn(
                  "inline-flex w-7 shrink-0 items-center justify-center rounded border px-1 py-0.5 font-mono text-[10px] leading-none font-bold uppercase",
                  isActive ? "border-border-strong bg-volt text-volt-ink" : "border-border bg-muted text-muted-foreground"
                )}
              >
                {item.shortLabel}
              </span>
              <span className="flex-1 truncate">{item.nativeLabel}</span>
              {isActive && <Check className="size-4 shrink-0 text-foreground" aria-hidden="true" />}
            </DropdownMenuItem>
          )
        })}
      </DropdownMenuContent>
    </DropdownMenu>
  )
}
