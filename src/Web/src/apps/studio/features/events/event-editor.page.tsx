import { useMemo, useState } from "react"
import { Link, useNavigate, useParams } from "react-router"
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { toast } from "sonner"
import { ArrowLeft, Ban, CheckCheck, ExternalLink, Rocket, ScanLine, ShieldAlert } from "lucide-react"

import type { EventDetail } from "@/shared/events"
import { ErrorState, LoadingState, PageHeader, StatusBadge } from "@/shared/components/states"
import { Button } from "@/shared/ui/button"
import { Input } from "@/shared/ui/input"
import { Label } from "@/shared/ui/label"
import {
  AlertDialog,
  AlertDialogAction,
  AlertDialogCancel,
  AlertDialogContent,
  AlertDialogDescription,
  AlertDialogFooter,
  AlertDialogHeader,
  AlertDialogTitle,
  AlertDialogTrigger
} from "@/shared/ui/alert-dialog"
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle, DialogTrigger } from "@/shared/ui/dialog"
import { config } from "@/shared/lib/config"
import { formatEventDate } from "@/shared/lib/format"
import { errorMessage } from "@/shared/lib/http"
import { useI18n, type TranslationKey } from "@/shared/i18n"
import { studioEventsApi } from "../../shared/api"
import { useCurrentOrg, useOrg } from "../../shared/org-context"
import { eventKits, type EventKitId } from "../../shared/event-kits"
import { ContentSection } from "./content-section"
import { applyKitToEvent, KitGrid, KitPicker, useStarterQuestions } from "./kit-picker"
import { BasicsForm, DesignSection, MediaSection, Section, TicketsSection, VenueSectionEditor, type BasicsValue } from "./sections"

const anchors: { id: string; label?: string; labelKey?: TranslationKey }[] = [
  { id: "basics", label: "Basics" },
  { id: "tickets", label: "Tickets" },
  { id: "setup", labelKey: "studio.kits.title" },
  { id: "sections", labelKey: "studio.blocks.title" },
  { id: "design", label: "Page design" },
  { id: "media", label: "Photos & video" },
  { id: "venue", label: "Venue" }
]

function CreateEvent() {
  const { t } = useI18n()
  const questions = useStarterQuestions()
  const [kitId, setKitId] = useState<EventKitId | null>(null)
  const org = useCurrentOrg()
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const empty = useMemo<BasicsValue>(() => ({ title: "", categoryId: "", description: "", location: "", startAtUtc: "", endAtUtc: "" }), [])
  const create = useMutation({
    mutationFn: async (v: BasicsValue) => {
      const id = await studioEventsApi.create({
        organizationId: org.id,
        categoryId: v.categoryId,
        title: v.title.trim(),
        description: v.description.trim(),
        location: v.location.trim(),
        startAtUtc: v.startAtUtc,
        endAtUtc: v.endAtUtc || null
      })
      const kit = eventKits.find((k) => k.id === kitId)
      if (kit) {
        // The draft exists either way: a failed setup must not look like a failed creation, or it gets created twice.
        await applyKitToEvent(id, kit, { tagline: null, heroBannerUrl: null, contentBlocks: [] }, questions).catch(() =>
          toast.warning(t("studio.kits.failed"))
        )
      }
      return id
    },
    onSuccess: (id) => {
      toast.success("Draft created", { description: "Add ticket tiers and design the page, then publish." })
      void queryClient.invalidateQueries({ queryKey: ["org-events", org.id] })
      void navigate(`/events/${id}#tickets`, { replace: true })
    },
    onError: (error) => toast.error(errorMessage(error, "Could not create the event"))
  })

  return (
    <div>
      <PageHeader eyebrow={org.name} title="New event" description="It starts as a private draft. Nobody sees it until you publish." />
      <div className="mb-8">
        <Section
          title={t("studio.kits.title")}
          description={t("studio.kits.createHint")}
          actions={
            kitId && (
              <Button type="button" variant="ghost" size="sm" onClick={() => setKitId(null)}>
                {t("studio.kits.none")}
              </Button>
            )
          }
        >
          <KitGrid value={kitId} onChange={setKitId} />
        </Section>
      </div>
      <Section title="Basics">
        <BasicsForm initial={empty} submitLabel="Create draft" busy={create.isPending} onSubmit={(v) => create.mutate(v)} />
      </Section>
    </div>
  )
}

function PublishAttestationDialog({ event, onPublished }: { event: EventDetail; onPublished: () => void }) {
  const [open, setOpen] = useState(false)
  const [agreed, setAgreed] = useState(false)
  const [permitRef, setPermitRef] = useState("")

  const policy = useQuery({
    queryKey: ["publish-attestation"],
    queryFn: ({ signal }) => studioEventsApi.publishAttestation(signal),
    enabled: open
  })

  const publish = useMutation({
    mutationFn: () =>
      studioEventsApi.publish(
        event.id,
        policy.data
          ? {
              attestationVersion: policy.data.version,
              attestationHash: policy.data.textSha256,
              permitReference: permitRef.trim() || null
            }
          : undefined
      ),
    onSuccess: () => {
      toast.success("Published — it’s on the storefront")
      setOpen(false)
      setAgreed(false)
      setPermitRef("")
      onPublished()
    },
    onError: (error) => toast.error(errorMessage(error))
  })

  return (
    <Dialog open={open} onOpenChange={setOpen}>
      <DialogTrigger asChild>
        <Button variant="volt" disabled={event.ticketTypes.length === 0} title={event.ticketTypes.length === 0 ? "Add a ticket tier first" : undefined}>
          <Rocket /> Publish
        </Button>
      </DialogTrigger>
      <DialogContent className="sm:max-w-lg">
        <DialogHeader>
          <DialogTitle className="font-display text-2xl font-extrabold uppercase">Publish compliance attestation</DialogTitle>
          <DialogDescription>
            Confirm your permits, content rights, and legal responsibility before making {event.title} public.
          </DialogDescription>
        </DialogHeader>
        {policy.isPending ? (
          <LoadingState rows={2} />
        ) : policy.isError ? (
          <ErrorState error={policy.error} onRetry={() => void policy.refetch()} />
        ) : (
          <div className="space-y-4">
            <ul className="max-h-56 space-y-2 overflow-y-auto rounded-md border-2 border-border bg-muted/40 p-3 text-xs">
              {policy.data.clauses.map((c) => (
                <li key={c.title}>
                  <strong className="block text-foreground">{c.title}</strong>
                  <span className="text-muted-foreground">{c.body}</span>
                </li>
              ))}
            </ul>
            <p className="font-mono text-[10px] text-muted-foreground">
              Version {policy.data.version} · SHA-256 {policy.data.textSha256.slice(0, 16)}…
            </p>
            <div>
              <Label htmlFor="pub-permit">Permit / licence reference (optional)</Label>
              <Input
                id="pub-permit"
                value={permitRef}
                onChange={(e) => setPermitRef(e.target.value)}
                placeholder="e.g. Municipal Permit #2026-441"
                className="mt-1"
              />
            </div>
            <label className="flex cursor-pointer items-start gap-2.5 text-sm">
              <input type="checkbox" checked={agreed} onChange={(e) => setAgreed(e.target.checked)} className="mt-1 size-4" />
              <span>I confirm on behalf of the organization that this listing satisfies every clause above.</span>
            </label>
          </div>
        )}
        <DialogFooter className="gap-2">
          <Button variant="outline" onClick={() => setOpen(false)}>
            Cancel
          </Button>
          <Button variant="volt" disabled={!agreed || !policy.data || publish.isPending} onClick={() => publish.mutate()}>
            <Rocket /> {publish.isPending ? "Publishing…" : "Confirm & publish"}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  )
}

function Lifecycle({ event }: { event: EventDetail }) {
  const queryClient = useQueryClient()
  const { can } = useOrg()
  const refresh = () => {
    void queryClient.invalidateQueries({ queryKey: ["studio-event", event.id] })
    void queryClient.invalidateQueries({ queryKey: ["org-events"] })
  }
  const run = useMutation({
    mutationFn: (action: "complete" | "cancel") => studioEventsApi[action](event.id),
    onSuccess: (_, action) => {
      toast.success(action === "complete" ? "Marked as completed" : "Event canceled — paid orders are refunded automatically")
      refresh()
    },
    onError: (error) => toast.error(errorMessage(error))
  })

  return (
    <div className="flex flex-wrap items-center gap-2">
      <StatusBadge status={event.status} />
      {event.status === "Draft" && <PublishAttestationDialog event={event} onPublished={refresh} />}
      {event.status === "Published" && (
        <>
          <Button asChild variant="outline">
            <a href={`${config.storefrontUrl}/events/${event.id}`} target="_blank" rel="noreferrer">
              <ExternalLink /> View live
            </a>
          </Button>
          {can("CheckIn") && (
            <Button asChild variant="outline">
              <Link to={`/door?event=${event.id}`}>
                <ScanLine /> Door
              </Link>
            </Button>
          )}
          {new Date(event.endAtUtc ?? event.startAtUtc).getTime() < Date.now() && (
            <Button variant="outline" disabled={run.isPending} onClick={() => run.mutate("complete")}>
              <CheckCheck /> Complete
            </Button>
          )}
        </>
      )}
      {(event.status === "Draft" || event.status === "Published") && (
        <AlertDialog>
          <AlertDialogTrigger asChild>
            <Button variant="ghost" className="text-destructive">
              <Ban /> Cancel event
            </Button>
          </AlertDialogTrigger>
          <AlertDialogContent>
            <AlertDialogHeader>
              <AlertDialogTitle>Cancel {event.title}?</AlertDialogTitle>
              <AlertDialogDescription>
                Sales stop immediately, every paid order is refunded in full and all tickets stop working. This can’t be undone.
              </AlertDialogDescription>
            </AlertDialogHeader>
            <AlertDialogFooter>
              <AlertDialogCancel>Keep it</AlertDialogCancel>
              <AlertDialogAction onClick={() => run.mutate("cancel")}>Cancel and refund</AlertDialogAction>
            </AlertDialogFooter>
          </AlertDialogContent>
        </AlertDialog>
      )}
    </div>
  )
}

function EditEvent({ eventId }: { eventId: string }) {
  const { t } = useI18n()
  const org = useCurrentOrg()
  const queryClient = useQueryClient()
  const event = useQuery({ queryKey: ["studio-event", eventId], queryFn: ({ signal }) => studioEventsApi.get(eventId, signal) })

  const basics = useMemo<BasicsValue | null>(
    () =>
      event.data
        ? {
            title: event.data.title,
            categoryId: event.data.categoryId,
            description: event.data.description,
            location: event.data.location,
            startAtUtc: event.data.startAtUtc,
            endAtUtc: event.data.endAtUtc ?? ""
          }
        : null,
    [event.data]
  )

  const saveBasics = useMutation({
    mutationFn: async (v: BasicsValue) => {
      const current = event.data!
      await studioEventsApi.update(eventId, { title: v.title.trim(), description: v.description.trim(), location: v.location.trim() })
      if (v.startAtUtc !== current.startAtUtc || (v.endAtUtc || null) !== current.endAtUtc) {
        await studioEventsApi.reschedule(eventId, { startAtUtc: v.startAtUtc, endAtUtc: v.endAtUtc || null })
      }
    },
    onSuccess: () => {
      toast.success("Saved")
      void queryClient.invalidateQueries({ queryKey: ["studio-event", eventId] })
      void queryClient.invalidateQueries({ queryKey: ["org-events", org.id] })
    },
    onError: (error) => toast.error(errorMessage(error))
  })

  if (event.isPending) return <LoadingState rows={2} />
  if (event.isError) return <ErrorState error={event.error} onRetry={() => void event.refetch()} />

  const data = event.data
  const editable = data.status === "Draft" || data.status === "Published"

  return (
    <div>
      <Button asChild variant="ghost" size="sm" className="mb-4 -ml-2">
        <Link to="/events">
          <ArrowLeft /> Events
        </Link>
      </Button>
      <PageHeader eyebrow={formatEventDate(data.startAtUtc, data.endAtUtc)} title={data.title} actions={<Lifecycle event={data} />} />

      <div className="grid gap-8 lg:grid-cols-[11rem_minmax(0,1fr)]">
        <nav aria-label="Editor sections" className="hidden lg:block">
          <ul className="sticky top-8 space-y-1">
            {anchors.map((a) => (
              <li key={a.id}>
                <a href={`#${a.id}`} className="block rounded-md px-3 py-2 text-sm font-semibold text-muted-foreground hover:bg-muted hover:text-foreground">
                  {a.labelKey ? t(a.labelKey) : a.label}
                </a>
              </li>
            ))}
          </ul>
        </nav>

        <div className="min-w-0 space-y-8">
          {data.status === "TakenDown" ? (
            <p className="flex items-start gap-2.5 rounded-md border-2 border-destructive bg-destructive/10 px-4 py-3 text-sm font-medium">
              <ShieldAlert className="mt-0.5 size-4 shrink-0 text-destructive" />
              <span>
                This event was taken down by Evently moderation and locked under <strong>Legal Hold</strong>. All listing fields, media, and ticket tiers are frozen as compliance evidence and can no longer be modified.
              </span>
            </p>
          ) : !editable ? (
            <p className="rounded-md border-2 border-border bg-muted px-4 py-3 text-sm">This event is {data.status.toLowerCase()} — it can no longer be edited.</p>
          ) : null}
          <fieldset disabled={!editable} className="min-w-0 space-y-8 disabled:opacity-70">
            <div id="basics" className="scroll-mt-8">
              <Section title="Basics">{basics && <BasicsForm initial={basics} submitLabel="Save basics" busy={saveBasics.isPending} onSubmit={(v) => saveBasics.mutate(v)} />}</Section>
            </div>
            <div id="tickets" className="scroll-mt-8">
              <TicketsSection event={data} />
            </div>
            <div id="setup" className="scroll-mt-8">
              <Section title={t("studio.kits.title")} description={t("studio.kits.description")}>
                <KitPicker event={data} />
              </Section>
            </div>
            <div id="sections" className="scroll-mt-8">
              <ContentSection event={data} />
            </div>
            <div id="design" className="scroll-mt-8">
              <DesignSection event={data} />
            </div>
            <div id="media" className="scroll-mt-8">
              <MediaSection event={data} />
            </div>
            <div id="venue" className="scroll-mt-8">
              <VenueSectionEditor event={data} />
            </div>
          </fieldset>
        </div>
      </div>
    </div>
  )
}

export function EventEditorPage() {
  const { eventId } = useParams()
  return eventId ? <EditEvent eventId={eventId} /> : <CreateEvent />
}
