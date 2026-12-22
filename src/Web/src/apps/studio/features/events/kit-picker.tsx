import { useState } from "react"
import { useMutation, useQueryClient } from "@tanstack/react-query"
import { toast } from "sonner"
import { Check, Wand2 } from "lucide-react"

import type { ContentBlock, EventDetail } from "@/shared/events"
import { withBuiltInBlocks } from "@/shared/events"
import { useI18n, type TranslationKey } from "@/shared/i18n"
import { errorMessage } from "@/shared/lib/http"
import { cn } from "@/shared/lib/utils"
import { Button } from "@/shared/ui/button"
import { studioEventsApi, type AppearanceBody } from "../../shared/api"
import { toPayload } from "../../shared/block-editing"
import { applyKit, eventKits, kitTemplate, type EventKit, type EventKitId } from "../../shared/event-kits"

export function useStarterQuestions(): string[] {
  const { t } = useI18n()
  return [t("studio.kits.questions.q1"), t("studio.kits.questions.q2"), t("studio.kits.questions.q3"), t("studio.kits.questions.q4"), t("studio.kits.questions.q5")]
}

/** The look of a kit, keeping what the organizer already wrote on top of the page. */
export function kitAppearance(kit: EventKit, current: { tagline: string | null; heroBannerUrl: string | null }): AppearanceBody {
  const { usePalette, ...design } = kitTemplate(kit).design
  return {
    ...design,
    backgroundColor: usePalette ? design.backgroundColor : null,
    foregroundColor: usePalette ? design.foregroundColor : null,
    darkAccentColor: usePalette ? design.darkAccentColor : null,
    darkBackgroundColor: usePalette ? design.darkBackgroundColor : null,
    darkForegroundColor: usePalette ? design.darkForegroundColor : null,
    tagline: current.tagline,
    heroBannerUrl: current.heroBannerUrl
  }
}

export async function applyKitToEvent(
  eventId: string,
  kit: EventKit,
  current: { tagline: string | null; heroBannerUrl: string | null; contentBlocks: ContentBlock[] },
  questions: string[]
) {
  await studioEventsApi.updateAppearance(eventId, kitAppearance(kit, current))
  await studioEventsApi.updateContentBlocks(eventId, toPayload(applyKit(withBuiltInBlocks(current.contentBlocks), kit, questions)))
}

function Swatch({ kit }: { kit: EventKit }) {
  const { design } = kitTemplate(kit)
  const bg = design.usePalette ? design.backgroundColor : "#f4efe4"
  const ink = design.usePalette ? design.foregroundColor : "#121210"
  const bars = kit.sections.slice(0, 5)
  return (
    <span aria-hidden className="flex h-16 w-14 shrink-0 flex-col gap-1 overflow-hidden rounded border-2 border-border-strong p-1" style={{ background: bg }}>
      <span className="h-4 rounded-[2px]" style={{ background: design.accentColor }} />
      {bars.map((s, i) => (
        <span
          key={i}
          className="h-1 rounded-[1px]"
          style={{ background: s.tone === "Accent" ? design.accentColor : ink, opacity: s.tone === "Inverted" || s.tone === "Accent" ? 1 : 0.35 }}
        />
      ))}
    </span>
  )
}

export function KitGrid({ value, onChange }: { value: EventKitId | null; onChange: (id: EventKitId) => void }) {
  const { t } = useI18n()
  return (
    <div className="grid gap-2.5 sm:grid-cols-2 xl:grid-cols-3">
      {eventKits.map((kit) => (
        <button
          key={kit.id}
          type="button"
          aria-pressed={value === kit.id}
          onClick={() => onChange(kit.id)}
          className={cn(
            "flex items-center gap-3 rounded-md border-2 p-3 text-left transition-colors hover:border-border-strong",
            value === kit.id ? "border-border-strong bg-muted" : "border-border"
          )}
        >
          <Swatch kit={kit} />
          <span className="min-w-0 flex-1">
            <span className="block text-sm font-bold">{t(`studio.kits.items.${kit.id}.name` as TranslationKey)}</span>
            <span className="block text-xs text-muted-foreground">{t(`studio.kits.items.${kit.id}.hint` as TranslationKey)}</span>
          </span>
          {value === kit.id && <Check aria-hidden className="size-4 shrink-0" />}
        </button>
      ))}
    </div>
  )
}

/** One decision instead of twenty: the type of event sets the look and the sections of the page. */
export function KitPicker({ event }: { event: EventDetail }) {
  const { t } = useI18n()
  const queryClient = useQueryClient()
  const questions = useStarterQuestions()
  const [selected, setSelected] = useState<EventKitId | null>(null)
  const apply = useMutation({
    mutationFn: (id: EventKitId) => applyKitToEvent(event.id, eventKits.find((k) => k.id === id)!, event, questions),
    onSuccess: () => {
      toast.success(t("studio.kits.applied"))
      setSelected(null)
    },
    onError: (error) => toast.error(errorMessage(error)),
    onSettled: () => void queryClient.invalidateQueries({ queryKey: ["studio-event", event.id] })
  })

  return (
    <div className="space-y-4">
      <KitGrid value={selected} onChange={setSelected} />
      <Button type="button" variant="volt" disabled={!selected || apply.isPending} onClick={() => selected && apply.mutate(selected)}>
        <Wand2 /> {apply.isPending ? t("common.saving") : t("studio.kits.apply")}
      </Button>
    </div>
  )
}
