import { useState } from "react"
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { toast } from "sonner"
import { Ban, CheckCircle2, Plus, ShieldAlert, Trash2 } from "lucide-react"

import { EmptyState, ErrorState, LoadingState, PageHeader, StatusBadge } from "@/shared/components/states"
import { useI18n, type TranslationKey } from "@/shared/i18n"
import { formatDateTime } from "@/shared/lib/format"
import { errorMessage } from "@/shared/lib/http"
import { safeHttpUrl } from "@/shared/lib/safe-url"
import { Button } from "@/shared/ui/button"
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle, DialogTrigger } from "@/shared/ui/dialog"
import { Input } from "@/shared/ui/input"
import { Label } from "@/shared/ui/label"
import { Textarea } from "@/shared/ui/textarea"
import { consoleApi } from "../../api"
import { ExportButton, RevealButton } from "../../shared/personal-data"

/** Values a newer server may add are shown as they are. */
const CATEGORIES: Record<string, TranslationKey> = {
  Fraud: "console.moderation.category.Fraud",
  IllegalContent: "console.moderation.category.IllegalContent",
  Copyright: "console.moderation.category.Copyright",
  NoPermit: "console.moderation.category.NoPermit",
  RegulatoryOrder: "console.moderation.category.RegulatoryOrder",
  Other: "console.moderation.category.Other"
}

const EVENT_STATUSES: Record<string, TranslationKey> = {
  Draft: "status.Draft",
  Published: "status.Published",
  Completed: "status.Completed",
  Canceled: "status.Canceled",
  TakenDown: "status.TakenDown"
}

/** In the order of the server's enum: the position is the value that is sent. */
const IDENTITY_KINDS = ["TaxId", "BillingEmail", "OwnerUserId", "MerchantFingerprint"] as const

const IDENTITIES: Record<string, TranslationKey> = {
  TaxId: "console.moderation.identity.TaxId",
  BillingEmail: "console.moderation.identity.BillingEmail",
  OwnerUserId: "console.moderation.identity.OwnerUserId",
  MerchantFingerprint: "console.moderation.identity.MerchantFingerprint"
}

/** Two files, two approvals: the event's own history, and what its buyers paid. */
function EvidenceExports({ eventId }: { eventId: string }) {
  const { t } = useI18n()

  return (
    <>
      <ExportButton
        label={t("console.access.eventEvidence")}
        target={{ scope: "event-evidence", parameters: { id: eventId } }}
        download={(reason) => consoleApi.downloadEventEvidence(eventId, reason)}
      />
      <ExportButton
        label={t("console.access.eventTransactions")}
        target={{ scope: "event-transactions", parameters: { id: eventId } }}
        download={(reason) => consoleApi.downloadEventTransactions(eventId, reason)}
      />
    </>
  )
}

function TakedownDialog({
  eventId,
  eventTitle,
  reportId
}: {
  eventId: string
  eventTitle: string
  reportId?: string
}) {
  const { t } = useI18n()
  const queryClient = useQueryClient()
  const [open, setOpen] = useState(false)
  const [reasonCode, setReasonCode] = useState("POLICY_VIOLATION")
  const [publicNotice, setPublicNotice] = useState(t("console.moderation.defaultNotice"))
  const [legalBasisRef, setLegalBasisRef] = useState("")
  const [suspendOrg, setSuspendOrg] = useState(false)
  const [blacklist, setBlacklist] = useState(false)

  const takedown = useMutation({
    mutationFn: () =>
      consoleApi.takedownEvent(eventId, {
        reasonCode: reasonCode.trim(),
        publicNotice: publicNotice.trim(),
        legalBasisRef: legalBasisRef.trim() || null,
        reportId: reportId ?? null,
        suspendOrganization: suspendOrg,
        blacklistIdentities: blacklist
      }),
    onSuccess: () => {
      toast.success(t("console.moderation.takenDown"))
      setOpen(false)
      void queryClient.invalidateQueries({ queryKey: ["moderation-queue"] })
      void queryClient.invalidateQueries({ queryKey: ["blocked-identities"] })
    },
    onError: (error) => toast.error(errorMessage(error))
  })

  return (
    <Dialog open={open} onOpenChange={setOpen}>
      <DialogTrigger asChild>
        <Button variant="destructive" size="sm">
          <Ban /> {t("console.moderation.takedown")}
        </Button>
      </DialogTrigger>
      <DialogContent className="sm:max-w-lg">
        <DialogHeader>
          <DialogTitle className="font-display text-2xl font-extrabold uppercase">{t("console.moderation.takedownTitle", { title: eventTitle })}</DialogTitle>
          <DialogDescription>
            {t("console.moderation.takedownDesc")}
          </DialogDescription>
        </DialogHeader>
        <div className="space-y-3">
          <div>
            <Label htmlFor={`td-code-${eventId}`}>{t("console.moderation.reasonCode")}</Label>
            <Input id={`td-code-${eventId}`} value={reasonCode} onChange={(e) => setReasonCode(e.target.value)} className="mt-1 font-mono" />
          </div>
          <div>
            <Label htmlFor={`td-notice-${eventId}`}>{t("console.moderation.notice")}</Label>
            <Textarea id={`td-notice-${eventId}`} rows={3} value={publicNotice} onChange={(e) => setPublicNotice(e.target.value)} className="mt-1" />
          </div>
          <div>
            <Label htmlFor={`td-ref-${eventId}`}>{t("console.moderation.legalRef")}</Label>
            <Input id={`td-ref-${eventId}`} value={legalBasisRef} onChange={(e) => setLegalBasisRef(e.target.value)} placeholder={t("console.moderation.legalRefExample")} className="mt-1" />
          </div>
          <label className="flex items-center gap-2 text-sm">
            <input type="checkbox" checked={suspendOrg} onChange={(e) => setSuspendOrg(e.target.checked)} className="size-4" />
            {t("console.moderation.alsoSuspend")}
          </label>
          <label className="flex items-center gap-2 text-sm">
            <input type="checkbox" checked={blacklist} onChange={(e) => setBlacklist(e.target.checked)} className="size-4" />
            {t("console.moderation.alsoBlock")}
          </label>
        </div>
        <DialogFooter className="gap-2">
          <Button variant="outline" onClick={() => setOpen(false)}>
            {t("common.cancel")}
          </Button>
          <Button variant="destructive" disabled={takedown.isPending || !reasonCode.trim() || !publicNotice.trim()} onClick={() => takedown.mutate()}>
            {takedown.isPending ? t("console.moderation.executing") : t("console.moderation.confirm")}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  )
}

export function ModerationPage() {
  const { t } = useI18n()
  const nameOf = (names: Record<string, TranslationKey>, value: string) => (names[value] ? t(names[value]) : value)
  const queryClient = useQueryClient()
  const [statusFilter, setStatusFilter] = useState("Open")
  const [blockKind, setBlockKind] = useState(0)
  const [blockValue, setBlockValue] = useState("")
  const [blockReason, setBlockReason] = useState("")

  const queueQuery = useQuery({
    queryKey: ["moderation-queue", statusFilter],
    queryFn: ({ signal }) => consoleApi.moderationQueue({ status: statusFilter || undefined }, signal)
  })
  const blockedQuery = useQuery({
    queryKey: ["blocked-identities"],
    queryFn: ({ signal }) => consoleApi.blockedIdentities(true, signal)
  })

  const dismiss = useMutation({
    mutationFn: ({ id, note }: { id: string; note: string }) => consoleApi.dismissReport(id, note),
    onSuccess: () => {
      toast.success(t("console.moderation.dismissed"))
      void queryClient.invalidateQueries({ queryKey: ["moderation-queue"] })
    },
    onError: (error) => toast.error(errorMessage(error))
  })

  const clearFlag = useMutation({
    mutationFn: (eventId: string) => consoleApi.clearEventFlag(eventId),
    onSuccess: () => {
      toast.success(t("console.moderation.flagCleared"))
      void queryClient.invalidateQueries({ queryKey: ["moderation-queue"] })
    },
    onError: (error) => toast.error(errorMessage(error))
  })

  const addBlock = useMutation({
    mutationFn: () => consoleApi.addBlockedIdentity({ kind: blockKind, rawValue: blockValue.trim(), reason: blockReason.trim() }),
    onSuccess: () => {
      toast.success(t("console.moderation.blockAdded"))
      setBlockValue("")
      setBlockReason("")
      void queryClient.invalidateQueries({ queryKey: ["blocked-identities"] })
    },
    onError: (error) => toast.error(errorMessage(error))
  })

  const removeBlock = useMutation({
    mutationFn: (id: string) => consoleApi.removeBlockedIdentity(id),
    onSuccess: () => {
      toast.success(t("console.moderation.unblocked"))
      void queryClient.invalidateQueries({ queryKey: ["blocked-identities"] })
    },
    onError: (error) => toast.error(errorMessage(error))
  })

  return (
    <div className="space-y-12">
      <PageHeader
        eyebrow={t("console.moderation.eyebrow")}
        title={t("console.moderationTitle")}
        description={t("console.moderation.description")}
        actions={
          <select
            aria-label={t("console.moderation.filter")}
            value={statusFilter}
            onChange={(e) => setStatusFilter(e.target.value)}
            className="h-10 rounded-md border-2 border-input bg-background px-3 text-sm"
          >
            <option value="Open">{t("console.moderation.openReports")}</option>
            <option value="">{t("console.moderation.allStatuses")}</option>
            <option value="ResolvedTakedown">{t("status.ResolvedTakedown")}</option>
            <option value="Dismissed">{t("status.Dismissed")}</option>
          </select>
        }
      />

      <section aria-labelledby="reports-heading">
        <h2 id="reports-heading" className="text-display mb-4 text-2xl uppercase">
          {t("console.moderation.queue")}
        </h2>
        {queueQuery.isPending ? (
          <LoadingState rows={2} />
        ) : queueQuery.isError ? (
          <ErrorState error={queueQuery.error} onRetry={() => void queueQuery.refetch()} />
        ) : (
          <div className="space-y-8">
            {queueQuery.data.reports.length === 0 ? (
              <EmptyState title={t("console.moderation.noReports")} />
            ) : (
              <div className="space-y-4">
                {queueQuery.data.reports.map((r) => (
                  <article key={r.id} className="rounded-lg border-2 border-border-strong bg-card p-5">
                    <div className="flex flex-wrap items-start justify-between gap-4">
                      <div className="min-w-0 space-y-1">
                        <div className="flex flex-wrap items-center gap-2">
                          <span className="font-mono text-xs font-bold">{r.referenceNumber}</span>
                          <StatusBadge status={r.status} />
                          <span className="rounded-full border border-border-strong px-2 py-0.5 font-mono text-[10px] font-bold uppercase">
                            {nameOf(CATEGORIES, r.category)}
                          </span>
                          <span className="font-mono text-xs text-muted-foreground">{t("console.moderation.sla", { minutes: r.slaElapsedMinutes })}</span>
                        </div>
                        <h3 className="font-display text-xl font-extrabold">
                          {r.eventTitle} <span className="text-sm font-normal text-muted-foreground">({r.organizationName} · {nameOf(EVENT_STATUSES, r.eventStatus)})</span>
                        </h3>
                        <p className="text-sm text-muted-foreground">{r.details}</p>
                        <div className="text-xs text-muted-foreground">
                          {t("console.moderation.reported", { at: formatDateTime(r.reportedAtUtc) })}
                          {r.reporterEmail && (
                            <>
                              {` ${t("console.moderation.reportedBy", { email: r.reporterEmail })} `}
                              <RevealButton reveal={(reason) => consoleApi.revealReporter(r.id, reason)}>
                                {(reporter) => <strong className="text-foreground">{reporter.reporterEmail}</strong>}
                              </RevealButton>
                            </>
                          )}
                          {safeHttpUrl(r.evidenceUrl) && (
                            <>
                              {" · "}
                              <a href={safeHttpUrl(r.evidenceUrl)!} target="_blank" rel="noopener noreferrer" className="underline">
                                {t("console.moderation.evidence")}
                              </a>
                            </>
                          )}
                        </div>
                      </div>
                      <div className="flex flex-wrap items-center gap-2">
                        <EvidenceExports eventId={r.eventId} />
                        {r.eventStatus !== "TakenDown" && (
                          <TakedownDialog eventId={r.eventId} eventTitle={r.eventTitle} reportId={r.id} />
                        )}
                        {r.status === "Open" && (
                          <Button
                            variant="ghost"
                            size="sm"
                            disabled={dismiss.isPending}
                            onClick={() => dismiss.mutate({ id: r.id, note: "Reviewed — no policy violation established." })}
                          >
                            <CheckCircle2 /> {t("console.moderation.dismiss")}
                          </Button>
                        )}
                      </div>
                    </div>
                  </article>
                ))}
              </div>
            )}

            {queueQuery.data.flaggedEvents.length > 0 && (
              <div>
                <h3 className="text-display mb-3 text-xl uppercase">{t("console.moderation.flags")}</h3>
                <div className="space-y-3">
                  {queueQuery.data.flaggedEvents.map((f) => (
                    <div key={f.eventId} className="flex flex-wrap items-center justify-between gap-4 rounded-lg border-2 border-warning/70 bg-warning/10 p-4">
                      <div>
                        <p className="flex items-center gap-2 font-semibold">
                          <ShieldAlert className="size-4 text-warning" /> {f.title} ({f.organizationName})
                        </p>
                        <p className="text-xs text-muted-foreground">{f.flagReason}</p>
                      </div>
                      <div className="flex flex-wrap items-center gap-2">
                        <EvidenceExports eventId={f.eventId} />
                        <TakedownDialog eventId={f.eventId} eventTitle={f.title} />
                        <Button variant="outline" size="sm" disabled={clearFlag.isPending} onClick={() => clearFlag.mutate(f.eventId)}>
                          {t("console.moderation.clearFlag")}
                        </Button>
                      </div>
                    </div>
                  ))}
                </div>
              </div>
            )}
          </div>
        )}
      </section>

      <section aria-labelledby="blacklist-heading" className="border-t-2 border-border-strong pt-8">
        <h2 id="blacklist-heading" className="text-display mb-4 text-2xl uppercase">
          {t("console.moderation.blocked")}
        </h2>
        <div className="grid gap-6 lg:grid-cols-[minmax(0,1fr)_22rem]">
          <div>
            {blockedQuery.isPending ? (
              <LoadingState rows={2} />
            ) : blockedQuery.isError ? (
              <ErrorState error={blockedQuery.error} onRetry={() => void blockedQuery.refetch()} />
            ) : blockedQuery.data.length === 0 ? (
              <EmptyState title={t("console.moderation.noBlocked")} />
            ) : (
              <div className="overflow-x-auto rounded-lg border-2 border-border-strong">
                <table className="w-full text-sm">
                  <thead className="bg-muted text-left font-mono text-[11px] tracking-wider uppercase">
                    <tr>
                      <th className="px-4 py-2.5">{t("console.moderation.kind")}</th>
                      <th className="px-4 py-2.5">{t("console.moderation.hint")}</th>
                      <th className="px-4 py-2.5">{t("console.moderation.reason")}</th>
                      <th className="px-4 py-2.5">{t("console.moderation.blockedAt")}</th>
                      <th className="px-4 py-2.5 text-right">{t("console.moderation.action")}</th>
                    </tr>
                  </thead>
                  <tbody className="divide-y divide-border bg-card">
                    {blockedQuery.data.map((b) => (
                      <tr key={b.id}>
                        <td className="px-4 py-2.5 text-xs">{nameOf(IDENTITIES, b.kind)}</td>
                        <td className="px-4 py-2.5 font-mono text-xs">{b.maskedHint}</td>
                        <td className="px-4 py-2.5 text-xs">{b.reason}</td>
                        <td className="px-4 py-2.5 text-xs text-muted-foreground">{formatDateTime(b.blockedAtUtc)}</td>
                        <td className="px-4 py-2.5 text-right">
                          <Button variant="ghost" size="sm" onClick={() => removeBlock.mutate(b.id)}>
                            <Trash2 className="size-3.5" /> {t("console.moderation.unblock")}
                          </Button>
                        </td>
                      </tr>
                    ))}
                  </tbody>
                </table>
              </div>
            )}
          </div>

          <div className="h-fit rounded-lg border-2 border-border-strong bg-card p-5">
            <h3 className="font-display text-lg font-extrabold uppercase">{t("console.moderation.addTitle")}</h3>
            <div className="mt-3 space-y-3">
              <div>
                <Label htmlFor="blk-kind">{t("console.moderation.identityType")}</Label>
                <select
                  id="blk-kind"
                  value={blockKind}
                  onChange={(e) => setBlockKind(Number(e.target.value))}
                  className="mt-1 h-10 w-full rounded-md border-2 border-input bg-background px-3 text-sm"
                >
                  {IDENTITY_KINDS.map((kind, value) => (
                    <option key={kind} value={value}>
                      {t(IDENTITIES[kind])}
                    </option>
                  ))}
                </select>
              </div>
              <div>
                <Label htmlFor="blk-val">{t("console.moderation.exactValue")}</Label>
                <Input id="blk-val" value={blockValue} onChange={(e) => setBlockValue(e.target.value)} className="mt-1 font-mono" />
              </div>
              <div>
                <Label htmlFor="blk-rsn">{t("console.moderation.reason")}</Label>
                <Input id="blk-rsn" value={blockReason} onChange={(e) => setBlockReason(e.target.value)} className="mt-1" />
              </div>
              <Button
                variant="destructive"
                className="w-full"
                disabled={addBlock.isPending || !blockValue.trim() || !blockReason.trim()}
                onClick={() => addBlock.mutate()}
              >
                <Plus /> {t("console.moderation.block")}
              </Button>
            </div>
          </div>
        </div>
      </section>
    </div>
  )
}
