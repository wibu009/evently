import { useState } from "react"
import { useMutation, useQueryClient } from "@tanstack/react-query"
import { toast } from "sonner"
import { Clock, Mail, Trash2, UserPlus } from "lucide-react"

import { useAuthContext } from "@/shared/auth"
import { PageHeader } from "@/shared/components/states"
import { Button } from "@/shared/ui/button"
import { Input } from "@/shared/ui/input"
import { Label } from "@/shared/ui/label"
import { useI18n } from "@/shared/i18n"
import { formatDateTime } from "@/shared/lib/format"
import { errorMessage } from "@/shared/lib/http"
import { organizationsApi } from "../../shared/api"
import { useCurrentOrg } from "../../shared/org-context"
import type { OrgRole } from "../../shared/types"

const roles: { value: OrgRole; label: string; can: string }[] = [
  { value: "Owner", label: "Owner", can: "Everything, including team and payouts" },
  { value: "Manager", label: "Manager", can: "Events, pages, promo codes, door, sales view" },
  { value: "Finance", label: "Finance", can: "Sales, revenue and refunds" },
  { value: "DoorStaff", label: "Door staff", can: "Scanning tickets at the door only" }
]

/** Who works on this organization, and with which role. Invitations are bound to an email address. */
export function TeamPage() {
  const { t } = useI18n()
  const org = useCurrentOrg()
  const { user } = useAuthContext()
  const queryClient = useQueryClient()
  const [email, setEmail] = useState("")
  const [role, setRole] = useState<OrgRole>("DoorStaff")
  const refresh = () => void queryClient.invalidateQueries({ queryKey: ["organization", org.id] })

  const announceExit = (atUtc: string) =>
    toast.info(t("studio.team.exitScheduled", { at: formatDateTime(atUtc) }), { description: t("studio.team.exitScheduledDesc") })

  const invite = useMutation({
    mutationFn: () => organizationsApi.invite(org.id, { email: email.trim(), role }),
    onSuccess: () => {
      toast.success(`Invitation for ${email.trim()}`, { description: "They join the moment they sign in to Studio with that (verified) email." })
      setEmail("")
      refresh()
    },
    onError: (error) => toast.error(errorMessage(error))
  })
  const change = useMutation({
    mutationFn: ({ memberId, next }: { memberId: string; next: OrgRole }) => organizationsApi.changeRole(org.id, memberId, next),
    onSuccess: (result) => {
      if (result.effectiveAtUtc) announceExit(result.effectiveAtUtc)
      else toast.success("Role updated")
      refresh()
    },
    onError: (error) => toast.error(errorMessage(error))
  })
  const remove = useMutation({
    mutationFn: (memberId: string) => organizationsApi.removeMember(org.id, memberId),
    onSuccess: (result) => {
      if (result.effectiveAtUtc) announceExit(result.effectiveAtUtc)
      else toast.success("Removed from the organization")
      refresh()
    },
    onError: (error) => toast.error(errorMessage(error))
  })

  const keepOwner = useMutation({
    mutationFn: (memberId: string) => organizationsApi.cancelOwnerExit(org.id, memberId),
    onSuccess: () => {
      toast.success(t("studio.team.exitCancelled"))
      refresh()
    },
    onError: (error) => toast.error(errorMessage(error))
  })

  return (
    <div>
      <PageHeader eyebrow={org.name} title="Team" description="Give each person only the role they need. Changes apply on their next request — access is checked on the server every time." />

      <form
        className="mb-10 grid gap-4 rounded-lg border-2 border-border-strong bg-card p-5 md:grid-cols-[2fr_1fr_auto] md:items-end"
        onSubmit={(e) => {
          e.preventDefault()
          if (email.trim()) invite.mutate()
        }}
      >
        <div className="space-y-1.5">
          <Label htmlFor="invite-email">Email</Label>
          <Input id="invite-email" type="email" value={email} onChange={(e) => setEmail(e.target.value)} placeholder="crew@yourvenue.com" />
        </div>
        <div className="space-y-1.5">
          <Label htmlFor="invite-role">Role</Label>
          <select id="invite-role" value={role} onChange={(e) => setRole(e.target.value as OrgRole)} className="h-10 w-full rounded-md border-2 border-input bg-background px-3 text-sm">
            {roles.map((r) => (
              <option key={r.value} value={r.value}>
                {r.label}
              </option>
            ))}
          </select>
        </div>
        <Button type="submit" variant="volt" disabled={invite.isPending || !email.trim()}>
          <UserPlus /> Invite
        </Button>
        <p className="text-xs text-muted-foreground md:col-span-3">{roles.find((r) => r.value === role)?.can}</p>
      </form>

      <ul className="divide-y-2 divide-border overflow-hidden rounded-lg border-2 border-border-strong bg-card">
        {org.members.map((m) => {
          const isMe = m.email.toLowerCase() === user?.email.toLowerCase()
          return (
            <li key={m.memberId} className="flex flex-wrap items-center gap-4 px-5 py-4">
              <span className="flex size-10 items-center justify-center rounded-full border-2 border-border-strong bg-muted font-bold uppercase">{m.email[0]}</span>
              <div className="min-w-0 flex-1">
                <p className="truncate font-semibold">
                  {m.email} {isMe && <span className="font-mono text-[10px] text-muted-foreground uppercase">(you)</span>}
                </p>
                {m.pending && (
                  <p className="flex items-center gap-1 text-xs text-muted-foreground">
                    <Mail className="size-3" /> Invited — joins on first sign-in
                  </p>
                )}
                {m.ownerExit && (
                  <div className="mt-1 flex flex-wrap items-center gap-2 text-xs">
                    <span className="flex items-center gap-1 font-semibold text-destructive">
                      <Clock className="size-3" />
                      {t(m.ownerExit.role ? "studio.team.losesOwner" : "studio.team.leavesOrganization", { at: formatDateTime(m.ownerExit.atUtc) })}
                    </span>
                    {org.myRole === "Owner" && (
                      <Button variant="outline" size="sm" disabled={keepOwner.isPending} onClick={() => keepOwner.mutate(m.memberId)}>
                        {t("studio.team.keepOwner")}
                      </Button>
                    )}
                  </div>
                )}
              </div>
              <select
                aria-label={`Role of ${m.email}`}
                value={m.role}
                disabled={change.isPending || m.ownerExit !== null}
                onChange={(e) => change.mutate({ memberId: m.memberId, next: e.target.value as OrgRole })}
                className="h-9 rounded-md border-2 border-input bg-background px-2 text-sm"
              >
                {roles.map((r) => (
                  <option key={r.value} value={r.value}>
                    {r.label}
                  </option>
                ))}
              </select>
              <Button variant="ghost" size="icon-sm" aria-label={`Remove ${m.email}`} disabled={remove.isPending || m.ownerExit !== null} onClick={() => remove.mutate(m.memberId)}>
                <Trash2 />
              </Button>
            </li>
          )
        })}
      </ul>
      <p className="mt-3 text-xs text-muted-foreground">An organization always keeps at least one owner. {t("studio.team.exitRule")}</p>
    </div>
  )
}
