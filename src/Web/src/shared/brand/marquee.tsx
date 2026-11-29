import { cn } from "@/shared/lib/utils"
/**
 * An endless ticker band. Children are rendered twice so the -50% translate
 * loops seamlessly; the second copy is hidden from assistive tech.
 */
export function Marquee({
  children,
  className,
  duration = 38,
  reverse = false
}: {
  children: React.ReactNode
  className?: string
  duration?: number
  reverse?: boolean
}) {
  const style = {
    "--marquee-duration": `${duration}s`,
    animationDirection: reverse ? "reverse" : "normal"
  } as React.CSSProperties

  return (
    <div className={cn("marquee-pause relative flex overflow-hidden", className)}>
      <div className="animate-marquee flex w-max shrink-0 items-center" style={style}>
        <div className="flex shrink-0 items-center">{children}</div>
        <div aria-hidden className="flex shrink-0 items-center">
          {children}
        </div>
      </div>
    </div>
  )
}

export function Star({ className }: { className?: string }) {
  return (
    <svg viewBox="0 0 24 24" aria-hidden className={cn("size-5 shrink-0", className)}>
      <path d="M12 0l2.6 9.4L24 12l-9.4 2.6L12 24l-2.6-9.4L0 12l9.4-2.6z" fill="currentColor" />
    </svg>
  )
}
