import { useMemo } from "react"
import { Link, useNavigate, useParams } from "react-router"
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { toast } from "sonner"
import { ArrowLeft, Ban, CheckCheck, ExternalLink, Rocket, ScanLine } from "lucide-react"

import type { EventDetail } from "@/features/catalog"
import { ErrorState, LoadingState, PageHeader, StatusBadge } from "@/shared/components/states"
import { Button } from "@/shared/ui/button"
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
import { config } from "@/shared/lib/config"
import { formatEventDate } from "@/shared/lib/format"
import { errorMessage } from "@/shared/lib/http"
import { studioEventsApi } from "../api"
import { useCurrentOrg, useOrg } from "../org-context"
import { BasicsForm, DesignSection, MediaSection, Section, TicketsSection, VenueSectionEditor, type BasicsValue } from "./event-editor/sections"

const anchors = [
  { id: "basics", label: "Basics" },
  { id: "tickets", label: "Tickets" },
  { id: "design", label: "Page design" },
  { id: "media", label: "Photos & video" },
  { id: "venue", label: "Venue" }
]

function CreateEvent() {
  const org = useCurrentOrg()
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const empty = useMemo<BasicsValue>(() => ({ title: "", categoryId: "", description: "", location: "", startAtUtc: "", endAtUtc: "" }), [])
  const create = useMutation({
    mutationFn: (v: BasicsValue) =>
      studioEventsApi.create({
        organizationId: org.id,
        categoryId: v.categoryId,
        title: v.title.trim(),
        description: v.description.trim(),
        location: v.location.trim(),
        startAtUtc: v.startAtUtc,
        endAtUtc: v.endAtUtc || null
      }),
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
      <Section title="Basics">
        <BasicsForm initial={empty} submitLabel="Create draft" busy={create.isPending} onSubmit={(v) => create.mutate(v)} />
      </Section>
    </div>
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
    mutationFn: (action: "publish" | "complete" | "cancel") => studioEventsApi[action](event.id),
    onSuccess: (_, action) => {
      toast.success(action === "publish" ? "Published — it’s on the storefront" : action === "complete" ? "Marked as completed" : "Event canceled — paid orders are refunded automatically")
      refresh()
    },
    onError: (error) => toast.error(errorMessage(error))
  })

  return (
    <div className="flex flex-wrap items-center gap-2">
      <StatusBadge status={event.status} />
      {event.status === "Draft" && (
        <Button variant="volt" disabled={run.isPending || event.ticketTypes.length === 0} onClick={() => run.mutate("publish")} title={event.ticketTypes.length === 0 ? "Add a ticket tier first" : undefined}>
          <Rocket /> Publish
        </Button>
      )}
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
                  {a.label}
                </a>
              </li>
            ))}
          </ul>
        </nav>

        <div className="min-w-0 space-y-8">
          {!editable && (
            <p className="rounded-md border-2 border-border bg-muted px-4 py-3 text-sm">This event is {data.status.toLowerCase()} — it can no longer be edited.</p>
          )}
          <fieldset disabled={!editable} className="min-w-0 space-y-8 disabled:opacity-70">
            <div id="basics" className="scroll-mt-8">
              <Section title="Basics">{basics && <BasicsForm initial={basics} submitLabel="Save basics" busy={saveBasics.isPending} onSubmit={(v) => saveBasics.mutate(v)} />}</Section>
            </div>
            <div id="tickets" className="scroll-mt-8">
              <TicketsSection event={data} />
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
