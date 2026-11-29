import { cn } from "@/shared/lib/utils"
/** The Evently mark: a ticket stub with a perforation, set beside a heavy wordmark. */
export function LogoMark({ className }: { className?: string }) {
  return (
    <svg viewBox="0 0 40 28" aria-hidden className={cn("h-6 w-auto", className)}>
      <path
        d="M3 1h34a2 2 0 0 1 2 2v6.5a4.5 4.5 0 0 0 0 9V25a2 2 0 0 1-2 2H3a2 2 0 0 1-2-2v-6.5a4.5 4.5 0 0 0 0-9V3a2 2 0 0 1 2-2z"
        fill="var(--volt)"
        stroke="var(--ink)"
        strokeWidth="2"
      />
      <path d="M27 5v18" stroke="var(--ink)" strokeWidth="2" strokeDasharray="2.4 2.4" />
      <path d="M8 10h13M8 14h9M8 18h13" stroke="var(--ink)" strokeWidth="2.4" strokeLinecap="round" />
    </svg>
  )
}

export function Logo({ className, compact = false }: { className?: string; compact?: boolean }) {
  return (
    <span className={cn("group inline-flex items-center gap-2", className)}>
      <LogoMark className="transition-transform duration-300 group-hover:-rotate-6" />
      {!compact && <span className="font-display text-[1.35rem] leading-none font-extrabold tracking-[-0.04em]">evently</span>}
    </span>
  )
}
