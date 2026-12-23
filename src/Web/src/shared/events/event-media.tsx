import { useState } from "react"
import { Play } from "lucide-react"

import type { EventImageResponse } from "./types"
import { translate, useI18n } from "@/shared/i18n"
import { safeHttpUrl } from "@/shared/lib/safe-url"
import { cn } from "@/shared/lib/utils"

function embedUrl(media: EventImageResponse): string | null {
  if (media.kind === "YouTube" && media.externalId && /^[A-Za-z0-9_-]{11}$/.test(media.externalId)) {
    // Privacy-enhanced domain: no cookies until the visitor presses play.
    return `https://www.youtube-nocookie.com/embed/${media.externalId}?autoplay=1&rel=0`
  }
  if (media.kind === "Vimeo" && media.externalId && /^\d{6,12}$/.test(media.externalId)) {
    return `https://player.vimeo.com/video/${media.externalId}?autoplay=1&dnt=1`
  }
  return null
}

function thumbnail(media: EventImageResponse): string | null {
  if (media.kind === "Image") return safeHttpUrl(media.imageUrl)
  if (media.kind === "YouTube" && media.externalId && /^[A-Za-z0-9_-]{11}$/.test(media.externalId)) {
    return `https://i.ytimg.com/vi/${media.externalId}/hqdefault.jpg`
  }
  return null
}

/**
 * One media item. Third-party players load only on click (a "facade"): the page stays fast and
 * no tracker runs for visitors who never press play.
 */
export function MediaFrame({ media, className, autoPlay = false }: { media: EventImageResponse; className?: string; autoPlay?: boolean }) {
  const { t } = useI18n()
  const [playing, setPlaying] = useState(false)

  if (media.kind === "Image") {
    const src = safeHttpUrl(media.imageUrl)
    if (!src) return null
    return <img src={src} alt={media.caption ?? ""} loading="lazy" className={cn("h-full w-full object-cover", className)} />
  }

  if (media.kind === "Video") {
    const src = safeHttpUrl(media.imageUrl)
    if (!src) return null
    return (
      <video
        src={src}
        className={cn("h-full w-full object-cover", className)}
        controls={!autoPlay}
        autoPlay={autoPlay}
        muted={autoPlay}
        loop={autoPlay}
        playsInline
        preload="metadata"
        aria-label={media.caption ?? t("eventDetail.eventVideo")}
      />
    )
  }

  const src = embedUrl(media)
  if (playing && src) {
    return (
      <iframe
        src={src}
        title={media.caption ?? t("eventDetail.eventVideo")}
        className={cn("h-full w-full", className)}
        allow="autoplay; encrypted-media; picture-in-picture; fullscreen"
        allowFullScreen
        referrerPolicy="strict-origin-when-cross-origin"
      />
    )
  }

  const thumb = thumbnail(media)
  return (
    <button
      type="button"
      onClick={() => setPlaying(true)}
      className={cn("group relative flex h-full w-full items-center justify-center overflow-hidden bg-ink", className)}
      aria-label={t("eventDetail.playVideo", { caption: media.caption ?? "video" })}
    >
      {thumb && <img src={thumb} alt="" loading="lazy" className="absolute inset-0 h-full w-full object-cover opacity-80 transition-transform duration-700 group-hover:scale-105" />}
      <span className="relative flex size-16 items-center justify-center rounded-full border-2 border-ink bg-volt text-volt-ink shadow-hard transition-transform group-hover:scale-110">
        <Play className="ml-1 size-7 fill-current" />
      </span>
    </button>
  )
}

/** Gallery: a large stage and a strip of thumbnails (images and videos mixed). */
export function MediaGallery({ media }: { media: EventImageResponse[] }) {
  const items = [...media].sort((a, b) => a.displayOrder - b.displayOrder)
  const [active, setActive] = useState(0)

  if (items.length === 0) return null
  const current = items[Math.min(active, items.length - 1)]

  return (
    <div>
      <div className="aspect-video overflow-hidden rounded-lg border-2 border-border-strong bg-muted">
        <MediaFrame key={current.imageId} media={current} />
      </div>
      {current.caption && <p className="mt-2 text-sm text-muted-foreground">{current.caption}</p>}
      {items.length > 1 && (
        <div className="mt-3 flex gap-2 overflow-x-auto pb-1" role="tablist" aria-label={translate("common.gallery")}>
          {items.map((item, i) => {
            const thumb = thumbnail(item)
            return (
              <button
                key={item.imageId}
                type="button"
                role="tab"
                aria-selected={i === active}
                aria-label={item.caption ?? `${item.kind} ${i + 1}`}
                onClick={() => setActive(i)}
                className={cn(
                  "relative h-16 w-24 shrink-0 overflow-hidden rounded-md border-2 bg-ink transition-all",
                  i === active ? "border-border-strong" : "border-border opacity-60 hover:opacity-100"
                )}
              >
                {thumb ? <img src={thumb} alt="" loading="lazy" className="h-full w-full object-cover" /> : null}
                {item.kind !== "Image" && <Play className="absolute inset-0 m-auto size-5 fill-paper text-paper drop-shadow" />}
              </button>
            )
          })}
        </div>
      )}
    </div>
  )
}
