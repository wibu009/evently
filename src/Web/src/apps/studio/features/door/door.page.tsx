import { useCallback, useEffect, useMemo, useRef, useState } from "react"
import { useSearchParams } from "react-router"
import { useQuery } from "@tanstack/react-query"
import { Camera, CameraOff, CheckCircle2, CopyX, HelpCircle, Keyboard, ShieldAlert, Shuffle, Undo2 } from "lucide-react"

import { ErrorState, LoadingState, PageHeader } from "@/shared/components/states"
import { useI18n, type TranslationKey } from "@/shared/i18n"
import { formatDateTime } from "@/shared/lib/format"
import { errorMessage } from "@/shared/lib/http"
import { cn } from "@/shared/lib/utils"
import { Button } from "@/shared/ui/button"
import { Input } from "@/shared/ui/input"
import { doorApi, organizationsApi, studioEventsApi } from "../../shared/api"
import { useCurrentOrg } from "../../shared/org-context"
import type { CheckInResult } from "../../shared/types"

declare global {
  interface Window {
    BarcodeDetector?: new (options?: { formats: string[] }) => {
      detect: (source: HTMLVideoElement) => Promise<Array<{ rawValue: string }>>
    }
  }
}

interface Scan {
  id: number
  code: string
  outcome: CheckInResult["outcome"] | "Error"
  at: Date
  message?: string
}

const OUTCOMES: Record<string, { labelKey: TranslationKey; tone: string; icon: typeof CheckCircle2 }> = {
  CheckedIn: { labelKey: "studio.door.admit", tone: "bg-success text-white", icon: CheckCircle2 },
  Duplicate: { labelKey: "studio.door.duplicate", tone: "bg-warning text-ink", icon: CopyX },
  Voided: { labelKey: "studio.door.voided", tone: "bg-destructive text-white", icon: Undo2 },
  WrongEvent: { labelKey: "studio.door.wrongEvent", tone: "bg-flare text-ink", icon: Shuffle },
  Invalid: { labelKey: "studio.door.invalid", tone: "bg-destructive text-white", icon: ShieldAlert },
  NotFound: { labelKey: "studio.door.unknown", tone: "bg-destructive text-white", icon: HelpCircle },
  Error: { labelKey: "studio.door.notChecked", tone: "bg-muted text-foreground", icon: HelpCircle }
}

/** Ignore the same code while it is still in front of the camera. */
const SAME_CODE_COOLDOWN_MS = 4_000
const DETECT_EVERY_MS = 250

/**
 * Door mode. One request per scan, idempotent by ticket code, bound to the selected event so
 * a valid ticket for another show is refused. The scanner keeps running through failures.
 */
export function DoorPage() {
  const { t, meta } = useI18n()
  const org = useCurrentOrg()
  const [params] = useSearchParams()
  const [eventId, setEventId] = useState(params.get("event") ?? "")
  const [cameraOn, setCameraOn] = useState(false)
  const [cameraError, setCameraError] = useState<TranslationKey | null>(null)
  const [manualCode, setManualCode] = useState("")
  const [scans, setScans] = useState<Scan[]>([])
  const [busy, setBusy] = useState(false)
  const videoRef = useRef<HTMLVideoElement | null>(null)
  const streamRef = useRef<MediaStream | null>(null)
  const lastRef = useRef<{ code: string; at: number } | null>(null)
  const idRef = useRef(0)

  const eventsQuery = useQuery({
    queryKey: ["org-events", org.id],
    queryFn: ({ signal }) => organizationsApi.events(org.id, signal)
  })

  const doorEvents = useMemo(() => {
    const now = Date.now()
    return (eventsQuery.data ?? [])
      .filter((e) => e.status === "Published" && new Date(e.endAtUtc ?? e.startAtUtc).getTime() > now - 12 * 3_600_000)
      .sort((a, b) => a.startAtUtc.localeCompare(b.startAtUtc))
  }, [eventsQuery.data])

  useEffect(() => {
    if (!eventId && doorEvents[0]) setEventId(doorEvents[0].id)
  }, [doorEvents, eventId])

  const statsQuery = useQuery({
    queryKey: ["event-statistics", eventId],
    queryFn: ({ signal }) => studioEventsApi.statistics(eventId, signal),
    enabled: eventId !== "",
    refetchInterval: 5_000
  })

  const submit = useCallback(
    async (raw: string) => {
      const code = raw.trim()
      if (!code || !eventId) return

      const last = lastRef.current
      if (last && last.code === code && Date.now() - last.at < SAME_CODE_COOLDOWN_MS) return
      lastRef.current = { code, at: Date.now() }

      setBusy(true)
      try {
        const result = await doorApi.checkInByCode(code, eventId)
        setScans((prev) => [{ id: ++idRef.current, code, outcome: result.outcome, at: new Date() }, ...prev].slice(0, 30))
        navigator.vibrate?.(result.outcome === "CheckedIn" ? 60 : [120, 60, 120])
      } catch (error) {
        setScans((prev) => [{ id: ++idRef.current, code, outcome: "Error" as const, at: new Date(), message: errorMessage(error) }, ...prev].slice(0, 30))
      } finally {
        setBusy(false)
      }
    },
    [eventId]
  )

  const stopCamera = useCallback(() => {
    streamRef.current?.getTracks().forEach((track) => track.stop())
    streamRef.current = null
    setCameraOn(false)
  }, [])

  const startCamera = useCallback(async () => {
    setCameraError(null)
    if (typeof window.BarcodeDetector !== "function") {
      setCameraError("studio.door.unsupported")
      return
    }
    try {
      streamRef.current = await navigator.mediaDevices.getUserMedia({ video: { facingMode: "environment" }, audio: false })
      setCameraOn(true)
    } catch {
      setCameraError("studio.door.denied")
    }
  }, [])

  useEffect(() => {
    if (!cameraOn || !videoRef.current || !streamRef.current || !window.BarcodeDetector) return

    const video = videoRef.current
    video.srcObject = streamRef.current
    void video.play().catch(() => undefined)

    const detector = new window.BarcodeDetector({ formats: ["qr_code"] })
    let stopped = false
    let detecting = false

    const id = window.setInterval(() => {
      if (stopped || detecting || video.readyState < 2) return
      detecting = true
      detector
        .detect(video)
        .then((codes) => {
          const value = codes[0]?.rawValue
          if (value) void submit(value)
        })
        .catch(() => undefined)
        .finally(() => {
          detecting = false
        })
    }, DETECT_EVERY_MS)

    return () => {
      stopped = true
      window.clearInterval(id)
    }
  }, [cameraOn, submit])

  useEffect(() => stopCamera, [stopCamera])

  const latest = scans[0]
  const latestStyle = latest ? OUTCOMES[latest.outcome] ?? OUTCOMES.Error : null

  if (eventsQuery.isPending) return <LoadingState />
  if (eventsQuery.isError) return <ErrorState error={eventsQuery.error} onRetry={() => void eventsQuery.refetch()} />

  return (
    <div>
      <PageHeader eyebrow={t("studio.door.eyebrow")} title={t("studio.door.title")} />

      <div className="mb-6 flex flex-col gap-3 sm:flex-row sm:items-end">
        <div className="flex-1 space-y-2">
          <label htmlFor="door-event" className="label-micro">
            {t("studio.door.event")}
          </label>
          <select
            id="door-event"
            value={eventId}
            onChange={(e) => setEventId(e.target.value)}
            className="h-12 w-full rounded-md border-2 border-border-strong bg-card px-3 font-semibold"
          >
            {doorEvents.length === 0 && <option value="">{t("studio.door.noEvents")}</option>}
            {doorEvents.map((e) => (
              <option key={e.id} value={e.id}>
                {e.title} — {formatDateTime(e.startAtUtc)}
              </option>
            ))}
          </select>
        </div>
        {statsQuery.data && (
          <div className="flex gap-6 rounded-md border-2 border-border-strong bg-card px-5 py-2">
            <p>
              <span className="label-micro block">{t("studio.door.inside")}</span>
              <span className="font-display text-3xl font-extrabold tabular-nums">{statsQuery.data.attendeesCheckedIn}</span>
            </p>
            <p>
              <span className="label-micro block">{t("studio.door.sold")}</span>
              <span className="font-display text-3xl font-extrabold tabular-nums">{statsQuery.data.ticketsSold}</span>
            </p>
          </div>
        )}
      </div>

      <div className="grid gap-6 lg:grid-cols-[minmax(0,1fr)_22rem]">
        <section className="space-y-4">
          <div className="relative aspect-video overflow-hidden rounded-lg border-2 border-border-strong bg-ink">
            {cameraOn ? (
              <video ref={videoRef} muted playsInline className="h-full w-full object-cover" />
            ) : (
              <div className="flex h-full flex-col items-center justify-center gap-3 p-6 text-center text-paper">
                <Camera className="size-10 text-volt" />
                <p className="max-w-xs text-sm text-paper/70">{t(cameraError ?? "studio.door.point")}</p>
              </div>
            )}
            {latest && latestStyle && (
              <div key={latest.id} className={cn("animate-stamp absolute inset-x-4 bottom-4 flex items-center gap-3 rounded-md px-4 py-3 shadow-hard-sm", latestStyle.tone)}>
                <latestStyle.icon className="size-7 shrink-0" />
                <div className="min-w-0">
                  <p className="font-display text-2xl leading-none font-extrabold uppercase">{t(latestStyle.labelKey)}</p>
                  <p className="truncate font-mono text-xs opacity-80">{latest.message ?? latest.code}</p>
                </div>
              </div>
            )}
          </div>

          <div className="flex flex-wrap gap-2">
            {cameraOn ? (
              <Button variant="outline" onClick={stopCamera}>
                <CameraOff /> {t("studio.door.stop")}
              </Button>
            ) : (
              <Button variant="volt" disabled={!eventId} onClick={() => void startCamera()}>
                <Camera /> {t("studio.door.start")}
              </Button>
            )}
          </div>

          <form
            className="flex gap-2"
            onSubmit={(e) => {
              e.preventDefault()
              lastRef.current = null
              void submit(manualCode)
              setManualCode("")
            }}
          >
            <label className="relative flex-1">
              <span className="sr-only">{t("studio.door.code")}</span>
              <Keyboard className="absolute top-1/2 left-3 size-4 -translate-y-1/2 text-muted-foreground" />
              <Input value={manualCode} onChange={(e) => setManualCode(e.target.value)} placeholder={t("studio.door.codeHint")} className="pl-9 font-mono" autoComplete="off" />
            </label>
            <Button type="submit" disabled={!manualCode.trim() || !eventId || busy}>
              {t("studio.door.checkIn")}
            </Button>
          </form>
        </section>

        <aside className="rounded-lg border-2 border-border-strong bg-card">
          <p className="border-b-2 border-border-strong p-4 font-display text-xl font-extrabold uppercase">{t("studio.door.recent")}</p>
          {scans.length === 0 ? (
            <p className="p-6 text-center text-sm text-muted-foreground">{t("studio.door.none")}</p>
          ) : (
            <ul className="max-h-[28rem] divide-y divide-border overflow-y-auto">
              {scans.map((scan) => {
                const style = OUTCOMES[scan.outcome] ?? OUTCOMES.Error
                return (
                  <li key={scan.id} className="flex items-center gap-3 px-4 py-3">
                    <span className={cn("flex size-7 shrink-0 items-center justify-center rounded-full", style.tone)}>
                      <style.icon className="size-4" />
                    </span>
                    <div className="min-w-0 flex-1">
                      <p className="text-sm font-semibold">{t(style.labelKey)}</p>
                      <p className="truncate font-mono text-[11px] text-muted-foreground">{scan.code}</p>
                    </div>
                    <time className="font-mono text-[11px] text-muted-foreground">{scan.at.toLocaleTimeString(meta.intlLocale)}</time>
                  </li>
                )
              })}
            </ul>
          )}
        </aside>
      </div>
    </div>
  )
}
