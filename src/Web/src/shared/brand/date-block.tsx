import { dateParts } from "@/features/catalog"
import { cn } from "@/shared/lib/utils"
/** Calendar-tear date block: MON over DD, set in display type. */
export function DateBlock({ utc, className, inverted = false }: { utc: string; className?: string; inverted?: boolean }) {
  const parts = dateParts(utc)

  return (
    <div
      className={cn(
        "flex w-14 shrink-0 flex-col items-center justify-center rounded-md border-2 border-border-strong py-1.5 leading-none",
        inverted ? "bg-foreground text-background" : "bg-background text-foreground",
        className
      )}
    >
      <span className="font-mono text-[9px] font-semibold tracking-[0.2em]">{parts.month}</span>
      <span className="font-display text-2xl font-extrabold tracking-tighter">{parts.day}</span>
    </div>
  )
}
