import { useEffect, useState } from "react"
import QRCode from "qrcode"

import { translate } from "@/shared/i18n"
import { Skeleton } from "@/shared/ui/skeleton"
import { cn } from "@/shared/lib/utils"
const cache = new Map<string, string>()

/**
 * Renders the ticket code as a scannable QR code (the exact payload the gate
 * scanner reads). Generated client-side and memoised per code.
 */
export function TicketQr({ code, className }: { code: string; className?: string }) {
  const [dataUrl, setDataUrl] = useState<string | null>(() => cache.get(code) ?? null)

  useEffect(() => {
    const cached = cache.get(code)
    if (cached) {
      setDataUrl(cached)
      return
    }

    let cancelled = false
    void QRCode.toDataURL(code, { width: 240, margin: 1, color: { dark: "#121210", light: "#ffffff" } })
      .then((url) => {
        cache.set(code, url)
        if (!cancelled) setDataUrl(url)
      })
      .catch(() => {
        if (!cancelled) setDataUrl(null)
      })

    return () => {
      cancelled = true
    }
  }, [code])

  if (!dataUrl) {
    return <Skeleton className={cn("size-20 rounded-md", className)} />
  }

  return (
    <img
      src={dataUrl}
      alt={translate("pass.qrAlt", { code })}
      width={240}
      height={240}
      className={cn("size-20 rounded-md border-2 border-ink bg-white p-1", className)}
    />
  )
}
