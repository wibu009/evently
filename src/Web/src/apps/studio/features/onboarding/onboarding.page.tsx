import { useState } from "react"
import { useNavigate } from "react-router"
import { useMutation, useQueryClient } from "@tanstack/react-query"
import { toast } from "sonner"
import { ArrowRight, BadgePercent, MailWarning, ScanLine, Users } from "lucide-react"

import { useAuthContext } from "@/shared/auth"
import { useI18n } from "@/shared/i18n"
import { LogoMark } from "@/shared/brand/logo"
import { Button } from "@/shared/ui/button"
import { Input } from "@/shared/ui/input"
import { Label } from "@/shared/ui/label"
import { errorMessage } from "@/shared/lib/http"
import { organizationsApi } from "../../shared/api"
import { useOrg } from "../../shared/org-context"

function slugify(name: string): string {
  return name
    .toLowerCase()
    .normalize("NFKD")
    .replace(/[̀-ͯ]/g, "")
    .replace(/[^a-z0-9]+/g, "-")
    .replace(/^-+|-+$/g, "")
    .slice(0, 40)
}

/** First run: open an organization. Free until you sell 10 000 a year; no card needed. */
export function OnboardingPage() {
  const { t } = useI18n()
  const navigate = useNavigate()
  const queryClient = useQueryClient()
  const { user, logout } = useAuthContext()
  const { organizations, select } = useOrg()
  const [name, setName] = useState("")
  const [slug, setSlug] = useState("")
  const [slugTouched, setSlugTouched] = useState(false)
  const handle = slugTouched ? slug : slugify(name)
  const validHandle = /^[a-z0-9](?:[a-z0-9-]{1,38}[a-z0-9])$/.test(handle)

  const create = useMutation({
    mutationFn: () => organizationsApi.create({ name: name.trim(), slug: handle }),
    onSuccess: async ({ id }) => {
      await queryClient.invalidateQueries({ queryKey: ["organizations"] })
      select(id)
      toast.success(`${name.trim()} is open`, { description: "Create your first event — it stays a draft until you publish." })
      void navigate("/events/new")
    },
    onError: (error) => toast.error(errorMessage(error, "Could not open the organization"))
  })

  return (
    <div className="grid min-h-svh lg:grid-cols-[1.1fr_1fr]">
      <section className="relative hidden overflow-hidden bg-ink p-12 text-paper lg:flex lg:flex-col lg:justify-between">
        <div className="dot-grid absolute inset-0 opacity-20" aria-hidden />
        <div className="relative flex items-center gap-3">
          <LogoMark className="h-8" />
          <span className="font-mono text-xs tracking-[0.3em] text-volt uppercase">Studio</span>
        </div>
        <div className="relative">
          <h1 className="text-mega uppercase">Run your own show.</h1>
          <ul className="mt-10 space-y-5 text-lg">
            <li className="flex gap-4"><BadgePercent className="mt-1 size-6 shrink-0 text-volt" /> {t("studio.currency.feePitch")}</li>
            <li className="flex gap-4"><Users className="mt-1 size-6 shrink-0 text-volt" /> Invite managers, finance and door staff — each sees only what their role needs.</li>
            <li className="flex gap-4"><ScanLine className="mt-1 size-6 shrink-0 text-volt" /> Scan tickets at the door from any phone.</li>
          </ul>
        </div>
        <p className="relative font-mono text-xs text-paper/50">Signed in as {user?.email}</p>
      </section>

      <section className="flex flex-col justify-center px-6 py-16 sm:px-16">
        <p className="label-micro">Step 1 of 1</p>
        <h2 className="text-display mt-3 text-5xl uppercase">Open your organization</h2>
        <p className="mt-3 max-w-md text-muted-foreground">The name fans see on your events. You can change it later; the handle is your public page.</p>

        {user && !user.emailVerified && (
          <p className="mt-6 flex max-w-md items-start gap-2 rounded-md border-2 border-warning/60 bg-warning/10 px-4 py-3 text-sm font-medium">
            <MailWarning className="mt-0.5 size-4 shrink-0 text-warning" /> Verify your email first — we sent you a link. Then sign in again.
          </p>
        )}

        <form
          className="mt-8 max-w-md space-y-5"
          onSubmit={(e) => {
            e.preventDefault()
            if (name.trim() && validHandle) create.mutate()
          }}
        >
          <div className="space-y-1.5">
            <Label htmlFor="org-name">Organization name</Label>
            <Input id="org-name" autoFocus maxLength={120} placeholder="Midnight Sound Collective" value={name} onChange={(e) => setName(e.target.value)} />
          </div>
          <div className="space-y-1.5">
            <Label htmlFor="org-slug">Public handle</Label>
            <div className="flex items-center rounded-md border-2 border-input focus-within:border-border-strong">
              <span className="pl-3 font-mono text-sm text-muted-foreground">evently/o/</span>
              <input
                id="org-slug"
                value={handle}
                onChange={(e) => {
                  setSlugTouched(true)
                  setSlug(e.target.value.toLowerCase())
                }}
                className="h-10 min-w-0 flex-1 bg-transparent px-1 font-mono text-sm outline-none"
              />
            </div>
            {!validHandle && handle.length > 0 && <p className="text-xs text-destructive">3–40 characters: lowercase letters, digits and dashes.</p>}
          </div>
          <div className="flex flex-wrap gap-3 pt-2">
            <Button type="submit" variant="volt" disabled={create.isPending || !name.trim() || !validHandle}>
              {create.isPending ? "Opening…" : "Open organization"} <ArrowRight />
            </Button>
            {organizations.length > 0 ? (
              <Button type="button" variant="outline" onClick={() => void navigate("/")}>
                Back to Studio
              </Button>
            ) : (
              <Button type="button" variant="ghost" onClick={() => void logout()}>
                Sign out
              </Button>
            )}
          </div>
          <p className="text-xs text-muted-foreground">Invited by a team? Sign in with the email they invited — you’ll land in their organization automatically.</p>
        </form>
      </section>
    </div>
  )
}
