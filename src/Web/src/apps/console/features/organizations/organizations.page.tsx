import { useState } from "react"
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { toast } from "sonner"
import { BadgeCheck, Ban, ExternalLink, RotateCcw, Search } from "lucide-react"

import { EmptyState, ErrorState, LoadingState, PageHeader } from "@/shared/components/states"
import { useI18n } from "@/shared/i18n"
import { Button } from "@/shared/ui/button"
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle } from "@/shared/ui/dialog"
import { Input } from "@/shared/ui/input"
import { Label } from "@/shared/ui/label"
import { Textarea } from "@/shared/ui/textarea"
import { config } from "@/shared/lib/config"
import { formatDateTime } from "@/shared/lib/format"
import { errorMessage } from "@/shared/lib/http"
import { cn } from "@/shared/lib/utils"
import { consoleApi, type PlatformOrganization } from "../../api"

const statuses = ["", "Unverified", "Verified", "Suspended"] as const

function SuspendDialog({ org, onDone }: { org: PlatformOrganization; onDone: () => void }) {
  const [open, setOpen] = useState(false)
  const [reason, setReason] = useState("")
  const suspend = useMutation({
    mutationFn: () => consoleApi.suspend(org.id, reason.trim()),
    onSuccess: () => {
      toast.success(`${org.name} suspended`, { description: "Sales and publishing stop now; sold tickets stay valid." })
      setOpen(false)
      onDone()
    },
    onError: (error) => toast.error(errorMessage(error))
  })

  return (
    <Dialog open={open} onOpenChange={setOpen}>
      <Button variant="ghost" size="sm" className="text-destructive" onClick={() => setOpen(true)}>
        <Ban /> Suspend
      </Button>
      <DialogContent>
        <DialogHeader>
          <DialogTitle>Suspend {org.name}?</DialogTitle>
          <DialogDescription>Publishing and ticket sales stop immediately and their events leave discovery. Tickets already sold keep working at the door. Owners see the reason.</DialogDescription>
        </DialogHeader>
        <div className="space-y-1.5">
          <Label htmlFor="suspend-reason">Reason (shown to the organizer)</Label>
          <Textarea id="suspend-reason" rows={3} maxLength={500} value={reason} onChange={(e) => setReason(e.target.value)} placeholder="Chargeback ratio above 2% — please contact trust@evently" />
        </div>
        <DialogFooter>
          <Button variant="outline" onClick={() => setOpen(false)}>
            Cancel
          </Button>
          <Button variant="destructive" disabled={!reason.trim() || suspend.isPending} onClick={() => suspend.mutate()}>
            Suspend
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  )
}

function StatusLabel({ org, withReason = true }: { org: PlatformOrganization; withReason?: boolean }) {
  return (
    <>
      <span className={cn("font-mono text-xs font-bold uppercase", org.status === "Verified" ? "text-sky" : org.status === "Suspended" ? "text-destructive" : "text-muted-foreground")}>{org.status}</span>
      {withReason && org.statusReason && <p className="max-w-56 truncate text-xs text-muted-foreground">{org.statusReason}</p>}
      {org.verificationRequestedAtUtc && (
        <p className="max-w-64 text-xs text-volt-ink [overflow-wrap:anywhere]" title={org.verificationRequestNote ?? undefined}>
          Verification requested {new Date(org.verificationRequestedAtUtc).toLocaleDateString()}
          {org.verificationRequestNote ? ` · “${org.verificationRequestNote}”` : ""}
        </p>
      )}
    </>
  )
}

function OrgLink({ org }: { org: PlatformOrganization }) {
  return (
    <>
      <a href={`${config.storefrontUrl}/o/${org.slug}`} target="_blank" rel="noreferrer" className="inline-flex items-start gap-1 font-semibold [overflow-wrap:anywhere] hover:underline">
        {org.name} <ExternalLink className="mt-1 size-3 shrink-0" />
      </a>
      <p className="font-mono text-[11px] text-muted-foreground">/o/{org.slug}</p>
    </>
  )
}

/** Moderation: verify new organizers (lifts the unverified limits), suspend bad actors, reinstate. */
export function OrganizationsPage() {
  const queryClient = useQueryClient()
  const [status, setStatus] = useState<(typeof statuses)[number]>("Unverified")
  const [search, setSearch] = useState("")
  const orgs = useQuery({
    queryKey: ["console-orgs", status, search],
    queryFn: ({ signal }) => consoleApi.organizations({ status: status || undefined, search: search.trim() || undefined }, signal)
  })
  const refresh = () => void queryClient.invalidateQueries({ queryKey: ["console-orgs"] })
  const act = useMutation({
    mutationFn: ({ id, action }: { id: string; action: "verify" | "reinstate" }) => consoleApi[action](id),
    onSuccess: (_, { action }) => {
      toast.success(action === "verify" ? "Verified — unverified limits lifted" : "Reinstated (back to unverified)")
      refresh()
    },
    onError: (error) => toast.error(errorMessage(error))
  })

  const actionsFor = (o: PlatformOrganization) => (
    <>
      {o.status === "Unverified" && (
        <Button size="sm" variant="outline" disabled={act.isPending} onClick={() => act.mutate({ id: o.id, action: "verify" })}>
          <BadgeCheck /> Verify
        </Button>
      )}
      {o.status === "Suspended" ? (
        <Button size="sm" variant="outline" disabled={act.isPending} onClick={() => act.mutate({ id: o.id, action: "reinstate" })}>
          <RotateCcw /> Reinstate
        </Button>
      ) : (
        <SuspendDialog org={o} onDone={refresh} />
      )}
    </>
  )

  return (
    <div>
      <PageHeader eyebrow="Trust & safety" title={useI18n().t("console.organizationsTitle")} description="New organizations sell within a starter plan (3 live events, about USD 2,000 of paid tickets each) that grows after their first paid event, until verified here." />
      <div className="mb-6 flex flex-wrap items-center gap-3">
        <div className="flex flex-wrap gap-2">
          {statuses.map((s) => (
            <button
              key={s || "all"}
              type="button"
              aria-pressed={status === s}
              onClick={() => setStatus(s)}
              className={cn("rounded-full border-2 px-3.5 py-1.5 text-[13px] font-semibold", status === s ? "border-border-strong bg-foreground text-background" : "border-border text-muted-foreground")}
            >
              {s || "All"}
            </button>
          ))}
        </div>
        <label className="relative ml-auto w-full sm:w-72">
          <span className="sr-only">Search organizations</span>
          <Search className="pointer-events-none absolute top-1/2 left-3 size-4 -translate-y-1/2 text-muted-foreground" />
          <Input value={search} onChange={(e) => setSearch(e.target.value)} placeholder="Name or handle" className="pl-9" />
        </label>
      </div>

      {orgs.isPending ? (
        <LoadingState />
      ) : orgs.isError ? (
        <ErrorState error={orgs.error} onRetry={() => void orgs.refetch()} />
      ) : orgs.data.length === 0 ? (
        <EmptyState title="Queue is clear" description="No organizations match." />
      ) : (
        <>
          {/* Phones: one card per organization with its actions in reach (the wide table hid them off-screen). */}
          <ul className="space-y-3 md:hidden">
            {orgs.data.map((o) => (
              <li key={o.id} className="rounded-lg border-2 border-border-strong bg-card p-4">
                <div className="flex items-start justify-between gap-3">
                  <div className="min-w-0">
                    <OrgLink org={o} />
                  </div>
                  <div className="shrink-0 text-right">
                    <StatusLabel org={o} withReason={false} />
                  </div>
                </div>
                {o.statusReason && <p className="mt-2 text-xs text-muted-foreground [overflow-wrap:anywhere]">{o.statusReason}</p>}
                <dl className="mt-3 grid grid-cols-3 gap-2 font-mono text-[11px] text-muted-foreground uppercase">
                  <div>
                    <dt>Team</dt>
                    <dd className="text-sm text-foreground tabular-nums">{o.members}</dd>
                  </div>
                  <div>
                    <dt>Events (live)</dt>
                    <dd className="text-sm text-foreground tabular-nums">
                      {o.events} ({o.liveEvents})
                    </dd>
                  </div>
                  <div>
                    <dt>Opened</dt>
                    <dd className="text-xs text-foreground normal-case">{formatDateTime(o.createdAtUtc)}</dd>
                  </div>
                </dl>
                <div className="mt-3 flex flex-wrap gap-2">{actionsFor(o)}</div>
              </li>
            ))}
          </ul>

          <div className="hidden overflow-x-auto rounded-lg border-2 border-border-strong md:block">
            <table className="w-full text-sm">
              <thead className="bg-muted text-left font-mono text-[11px] tracking-wider uppercase">
                <tr>
                  <th className="px-4 py-3">Organization</th>
                  <th className="px-4 py-3">Status</th>
                  <th className="px-4 py-3 text-right">Team</th>
                  <th className="px-4 py-3 text-right whitespace-nowrap">Events (live)</th>
                  <th className="px-4 py-3">Opened</th>
                  <th className="px-4 py-3" />
                </tr>
              </thead>
              <tbody className="divide-y-2 divide-border bg-card">
                {orgs.data.map((o) => (
                  <tr key={o.id}>
                    <td className="px-4 py-3">
                      <OrgLink org={o} />
                    </td>
                    <td className="px-4 py-3">
                      <StatusLabel org={o} />
                    </td>
                    <td className="px-4 py-3 text-right tabular-nums">{o.members}</td>
                    <td className="px-4 py-3 text-right tabular-nums">
                      {o.events} ({o.liveEvents})
                    </td>
                    <td className="px-4 py-3 whitespace-nowrap">{formatDateTime(o.createdAtUtc)}</td>
                    <td className="px-4 py-3 text-right whitespace-nowrap">{actionsFor(o)}</td>
                  </tr>
                ))}
              </tbody>
            </table>
          </div>
        </>
      )}
    </div>
  )
}
