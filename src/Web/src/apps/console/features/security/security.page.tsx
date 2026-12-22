import { useState } from "react"
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { toast } from "sonner"
import { Check, Lock, LockOpen, X } from "lucide-react"

import { EmptyState, ErrorState, LoadingState, PageHeader } from "@/shared/components/states"
import { useI18n, type TranslationKey } from "@/shared/i18n"
import { formatDateTime } from "@/shared/lib/format"
import { errorMessage } from "@/shared/lib/http"
import { Button } from "@/shared/ui/button"
import { cn } from "@/shared/lib/utils"
import { consoleApi, type MySecurity, type StaffAccount } from "../../api"
import { ReasonDialog } from "../../shared/personal-data"

const scopeKeys: Record<string, TranslationKey> = {
  "event-evidence": "console.security.scope.eventEvidence",
  "event-transactions": "console.security.scope.eventTransactions",
  "fee-statement": "console.security.scope.feeStatement",
  "fee-statement-seller": "console.security.scope.feeStatementSeller",
  "report-reporter": "console.security.scope.reportReporter",
  "user-profile": "console.security.scope.userProfile"
}

const actionKeys: Record<string, TranslationKey> = {
  Reveal: "console.security.action.reveal",
  Export: "console.security.action.export",
  RequestApproval: "console.security.action.requestApproval",
  ApproveExport: "console.security.action.approveExport",
  RejectExport: "console.security.action.rejectExport",
  LockStaff: "console.security.action.lockStaff",
  UnlockStaff: "console.security.action.unlockStaff",
  AutoLock: "console.security.action.autoLock"
}

const outcomeKeys: Record<string, TranslationKey> = {
  Granted: "console.security.outcome.granted",
  Denied: "console.security.outcome.denied",
  OverQuota: "console.security.outcome.overQuota",
  ApprovalMissing: "console.security.outcome.approvalMissing"
}

function useLabel() {
  const { t } = useI18n()
  return (keys: Record<string, TranslationKey>, value: string | null) => (value && keys[value] ? t(keys[value]) : (value ?? "—"))
}

function Usage({ label, used, limit }: { label: string; used: number; limit: number }) {
  return (
    <div className="rounded-lg border-2 border-border-strong bg-card p-5">
      <p className="label-micro">{label}</p>
      <p className={cn("mt-2 font-display text-3xl font-extrabold tabular-nums", used >= limit && "text-destructive")}>
        {used} / {limit}
      </p>
    </div>
  )
}

function Approvals({ me }: { me: MySecurity | undefined }) {
  const { t } = useI18n()
  const label = useLabel()
  const queryClient = useQueryClient()
  const approvals = useQuery({ queryKey: ["console-security", "approvals"], queryFn: ({ signal }) => consoleApi.exportApprovals(signal) })
  const decide = useMutation({
    mutationFn: ({ id, approve }: { id: string; approve: boolean }) => consoleApi.decideExport(id, approve),
    onSuccess: (_, { approve }) => toast.success(t(approve ? "console.security.approved" : "console.security.rejected")),
    onError: (error) => toast.error(errorMessage(error)),
    onSettled: () => void queryClient.invalidateQueries({ queryKey: ["console-security"] })
  })

  return (
    <section aria-labelledby="approvals-heading">
      <h2 id="approvals-heading" className="text-display text-2xl uppercase">
        {t("console.security.approvalsTitle")}
      </h2>
      <p className="mt-1 mb-4 max-w-2xl text-sm text-muted-foreground">{t("console.security.approvalsDescription")}</p>
      {approvals.isPending ? (
        <LoadingState />
      ) : approvals.isError ? (
        <ErrorState error={approvals.error} onRetry={() => void approvals.refetch()} />
      ) : approvals.data.length === 0 ? (
        <EmptyState title={t("console.security.noApprovals")} />
      ) : (
        <ul className="space-y-3">
          {approvals.data.map((a) => (
            <li key={a.id} className="flex flex-wrap items-center justify-between gap-4 rounded-lg border-2 border-border-strong bg-card p-4">
              <div className="min-w-0">
                <p className="font-semibold">
                  {label(scopeKeys, a.scope)} · {a.requesterName ?? a.requesterId}
                </p>
                <p className="text-sm [overflow-wrap:anywhere]">{a.reason}</p>
                <p className="font-mono text-xs [overflow-wrap:anywhere] text-muted-foreground">
                  {a.resource} · {t("console.security.expires", { time: formatDateTime(a.expiresAtUtc) })}
                </p>
              </div>
              {a.status === "Approved" ? (
                <span className="text-sm font-semibold text-success">{t("console.security.ready")}</span>
              ) : a.requesterId === me?.staffId ? (
                <span className="text-sm text-muted-foreground">{t("console.security.waiting")}</span>
              ) : (
                <div className="flex gap-2">
                  <Button size="sm" disabled={decide.isPending || !me} onClick={() => decide.mutate({ id: a.id, approve: true })}>
                    <Check /> {t("console.security.approve")}
                  </Button>
                  <Button size="sm" variant="outline" disabled={decide.isPending || !me} onClick={() => decide.mutate({ id: a.id, approve: false })}>
                    <X /> {t("console.security.reject")}
                  </Button>
                </div>
              )}
            </li>
          ))}
        </ul>
      )}
    </section>
  )
}

function LockControl({ account, isMe }: { account: StaffAccount; isMe: boolean }) {
  const { t } = useI18n()
  const queryClient = useQueryClient()
  const [open, setOpen] = useState(false)
  const locked = account.lockedAtUtc !== null
  const change = useMutation({
    mutationFn: (reason: string) => (locked ? consoleApi.unlockStaff(account.id, reason) : consoleApi.lockStaff(account.id, reason)),
    onSuccess: () => {
      setOpen(false)
      toast.success(t(locked ? "console.security.unlocked" : "console.security.lockedNow"))
    },
    onError: (error) => toast.error(errorMessage(error)),
    onSettled: () => void queryClient.invalidateQueries({ queryKey: ["console-security"] })
  })

  return (
    <ReasonDialog
      open={open}
      onOpenChange={setOpen}
      trigger={
        <Button size="sm" variant={locked ? "outline" : "destructive"}>
          {locked ? <LockOpen /> : <Lock />} {t(locked ? "console.security.unlock" : "console.security.lock")}
        </Button>
      }
      title={`${t(locked ? "console.security.unlock" : "console.security.lock")} · ${account.displayName ?? account.email ?? account.id}`}
      description={t(locked ? "console.security.unlockDescription" : isMe ? "console.security.lockSelfDescription" : "console.security.lockDescription")}
      confirmLabel={t(locked ? "console.security.unlock" : "console.security.lock")}
      destructive={!locked}
      pending={change.isPending}
      onConfirm={(reason) => change.mutate(reason)}
    />
  )
}

function Staff({ me }: { me: MySecurity | undefined }) {
  const { t } = useI18n()
  const staff = useQuery({ queryKey: ["console-security", "staff"], queryFn: ({ signal }) => consoleApi.staff(signal) })

  return (
    <section aria-labelledby="staff-heading">
      <h2 id="staff-heading" className="text-display text-2xl uppercase">
        {t("console.security.staffTitle")}
      </h2>
      <p className="mt-1 mb-4 max-w-2xl text-sm text-muted-foreground">{t("console.security.staffDescription")}</p>
      {staff.isPending ? (
        <LoadingState />
      ) : staff.isError ? (
        <ErrorState error={staff.error} onRetry={() => void staff.refetch()} />
      ) : (
        <ul className="space-y-3">
          {staff.data.map((s) => (
            <li
              key={s.id}
              className={cn("flex flex-wrap items-center justify-between gap-4 rounded-lg border-2 bg-card p-4", s.lockedAtUtc ? "border-destructive" : "border-border-strong")}
            >
              <div className="min-w-0">
                <p className="font-semibold [overflow-wrap:anywhere]">
                  {s.displayName ?? s.email ?? s.id} {s.id === me?.staffId && <span className="text-muted-foreground">({t("console.security.you")})</span>}
                </p>
                <p className="text-xs [overflow-wrap:anywhere] text-muted-foreground">
                  {s.email} · {t("console.security.lastSeen", { time: formatDateTime(s.lastSeenAtUtc) })}
                </p>
                {s.lockedAtUtc && (
                  <p className="mt-1 text-sm font-semibold [overflow-wrap:anywhere] text-destructive">
                    {t("console.security.lockedSince", { time: formatDateTime(s.lockedAtUtc) })} · {s.lockReason}
                  </p>
                )}
              </div>
              <LockControl account={s} isMe={s.id === me?.staffId} />
            </li>
          ))}
        </ul>
      )}
    </section>
  )
}

const LOG_PAGE_SIZE = 50

function AccessLog() {
  const { t } = useI18n()
  const label = useLabel()
  const [page, setPage] = useState(1)
  const log = useQuery({ queryKey: ["console-security", "log", page], queryFn: ({ signal }) => consoleApi.securityLog(page, signal) })

  return (
    <section aria-labelledby="log-heading">
      <h2 id="log-heading" className="text-display text-2xl uppercase">
        {t("console.security.logTitle")}
      </h2>
      <p className="mt-1 mb-4 max-w-2xl text-sm text-muted-foreground">{t("console.security.logDescription")}</p>
      {log.isPending ? (
        <LoadingState />
      ) : log.isError ? (
        <ErrorState error={log.error} onRetry={() => void log.refetch()} />
      ) : log.data.length === 0 ? (
        <EmptyState title={t("console.security.noLog")} />
      ) : (
        <div className="overflow-x-auto rounded-lg border-2 border-border-strong">
          <table className="w-full min-w-[48rem] text-sm">
            <thead className="bg-muted text-left font-mono text-[11px] tracking-wider uppercase">
              <tr>
                <th className="px-4 py-3">{t("console.security.column.when")}</th>
                <th className="px-4 py-3">{t("console.security.column.who")}</th>
                <th className="px-4 py-3">{t("console.security.column.what")}</th>
                <th className="px-4 py-3">{t("console.security.column.result")}</th>
                <th className="px-4 py-3">{t("console.security.column.reason")}</th>
              </tr>
            </thead>
            <tbody className="divide-y-2 divide-border bg-card">
              {log.data.map((l) => (
                <tr key={l.id}>
                  <td className="px-4 py-3 text-xs whitespace-nowrap">{formatDateTime(l.occurredAtUtc)}</td>
                  <td className="px-4 py-3">{l.staffName ?? l.staffId}</td>
                  <td className="px-4 py-3">
                    {label(actionKeys, l.action)}
                    {l.scope && <span className="block text-xs text-muted-foreground">{label(scopeKeys, l.scope)}</span>}
                    {l.resource && <span className="block font-mono text-[11px] [overflow-wrap:anywhere] text-muted-foreground">{l.resource}</span>}
                  </td>
                  <td className={cn("px-4 py-3 font-semibold", l.outcome === "Granted" ? "text-success" : "text-destructive")}>{label(outcomeKeys, l.outcome)}</td>
                  <td className="px-4 py-3 text-xs [overflow-wrap:anywhere]">{l.reason}</td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
      <div className="mt-4 flex gap-2">
        <Button variant="outline" size="sm" disabled={page === 1} onClick={() => setPage((p) => p - 1)}>
          {t("console.security.newer")}
        </Button>
        <Button variant="outline" size="sm" disabled={(log.data?.length ?? 0) < LOG_PAGE_SIZE} onClick={() => setPage((p) => p + 1)}>
          {t("console.security.older")}
        </Button>
      </div>
    </section>
  )
}

/** Who can see what, who looked at what, and the switch that stops an account at once. */
export function SecurityPage() {
  const { t } = useI18n()
  const me = useQuery({ queryKey: ["console-security", "me"], queryFn: ({ signal }) => consoleApi.mySecurity(signal) })

  return (
    <div className="space-y-12">
      <PageHeader eyebrow={t("console.security.eyebrow")} title={t("console.security.title")} description={t("console.security.description")} />
      {me.data && (
        <div className="grid gap-4 sm:grid-cols-2 lg:max-w-2xl">
          <Usage label={t("console.security.revealsToday")} used={me.data.revealsUsed} limit={me.data.revealsLimit} />
          <Usage label={t("console.security.exportsToday")} used={me.data.exportsUsed} limit={me.data.exportsLimit} />
        </div>
      )}
      <Approvals me={me.data} />
      <Staff me={me.data} />
      <AccessLog />
    </div>
  )
}
