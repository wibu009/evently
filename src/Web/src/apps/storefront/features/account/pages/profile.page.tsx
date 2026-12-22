import { useEffect, useState } from "react"
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { Copy, KeyRound, ShieldCheck } from "lucide-react"
import { toast } from "sonner"

import { useAuthContext } from "@/shared/auth"
import { ErrorState, LoadingState, PageHeader } from "@/shared/components/states"
import { useI18n } from "@/shared/i18n"
import { config } from "@/shared/lib/config"
import { errorMessage } from "@/shared/lib/http"
import { Button } from "@/shared/ui/button"
import { Input } from "@/shared/ui/input"
import { Label } from "@/shared/ui/label"
import { usersApi } from "../api"
import { SecureAccount } from "../secure-account"

/** Keycloak's account console: password, 2FA, passkeys and sessions live with the IdP. */
const accountConsoleUrl = `${config.oidc.authority}/account`

export function ProfilePage() {
  const { t } = useI18n()
  const queryClient = useQueryClient()
  const { user } = useAuthContext()
  const [firstName, setFirstName] = useState("")
  const [lastName, setLastName] = useState("")

  const profileQuery = useQuery({
    queryKey: ["my-profile", user?.id],
    queryFn: ({ signal }) => usersApi.myProfile(signal)
  })

  useEffect(() => {
    if (profileQuery.data) {
      setFirstName(profileQuery.data.firstName)
      setLastName(profileQuery.data.lastName)
    }
  }, [profileQuery.data])

  const save = useMutation({
    mutationFn: () => usersApi.updateMyProfile({ firstName: firstName.trim(), lastName: lastName.trim() }),
    onSuccess: () => {
      toast.success("Profile saved")
      void queryClient.invalidateQueries({ queryKey: ["my-profile"] })
    },
    onError: (error) => toast.error(errorMessage(error))
  })

  if (profileQuery.isPending) return <LoadingState />
  if (profileQuery.isError) return <ErrorState error={profileQuery.error} onRetry={() => void profileQuery.refetch()} />

  const profile = profileQuery.data
  const dirty = firstName.trim() !== profile.firstName || lastName.trim() !== profile.lastName
  const valid = firstName.trim().length > 0 && lastName.trim().length > 0

  return (
    <div>
      <PageHeader eyebrow={t("customer.profileEyebrow")} title={t("customer.profileTitle")} description="How you appear on tickets and receipts." />

      <div className="grid gap-8 lg:grid-cols-[minmax(0,1fr)_22rem]">
        <form
          className="space-y-6 rounded-lg border-2 border-border-strong bg-card p-6"
          onSubmit={(e) => {
            e.preventDefault()
            if (dirty && valid) save.mutate()
          }}
        >
          <div className="grid gap-4 sm:grid-cols-2">
            <div className="space-y-2">
              <Label htmlFor="firstName">First name</Label>
              <Input id="firstName" value={firstName} maxLength={100} onChange={(e) => setFirstName(e.target.value)} required />
            </div>
            <div className="space-y-2">
              <Label htmlFor="lastName">Last name</Label>
              <Input id="lastName" value={lastName} maxLength={100} onChange={(e) => setLastName(e.target.value)} required />
            </div>
          </div>
          <div className="space-y-2">
            <Label htmlFor="email">Email</Label>
            <Input id="email" value={profile.email} disabled />
            <p className="text-xs text-muted-foreground">Your sign-in email is managed in your security settings.</p>
          </div>
          <Button type="submit" disabled={!dirty || !valid || save.isPending}>
            {save.isPending ? "Saving…" : "Save changes"}
          </Button>
        </form>

        <aside className="space-y-4">
          <div className="rounded-lg border-2 border-border-strong bg-ink p-5 text-paper">
            <p className="flex items-center gap-2 font-mono text-[10px] font-semibold tracking-[0.2em] text-volt uppercase">
              <ShieldCheck className="size-3.5" /> Security
            </p>
            <p className="mt-2 font-display text-2xl leading-tight font-extrabold tracking-tight">Password, 2FA &amp; passkeys</p>
            <p className="mt-2 text-sm text-paper/70">Managed by Evently Identity — Evently itself never sees your password.</p>
            <Button asChild variant="volt" size="sm" className="mt-4">
              <a href={accountConsoleUrl} target="_blank" rel="noreferrer">
                <KeyRound /> Open security settings
              </a>
            </Button>
          </div>

          <SecureAccount email={profile.email} />

          <div className="rounded-lg border-2 border-border p-5">
            <p className="label-micro">Customer ID</p>
            <p className="mt-2 font-mono text-xs break-all">{profile.id}</p>
            <p className="mt-2 text-xs text-muted-foreground">Share it with a friend so they can transfer a ticket to you.</p>
            <Button
              variant="ghost"
              size="sm"
              className="-ml-2 mt-2"
              onClick={() => {
                void navigator.clipboard.writeText(profile.id).then(() => toast.success("Copied"))
              }}
            >
              <Copy /> Copy
            </Button>
          </div>
        </aside>
      </div>
    </div>
  )
}
