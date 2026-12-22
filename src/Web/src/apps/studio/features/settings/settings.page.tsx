import { useEffect, useState } from "react"
import { Link } from "react-router"
import { useMutation, useQueryClient } from "@tanstack/react-query"
import { toast } from "sonner"
import { ExternalLink, Palette, Save } from "lucide-react"

import { PageHeader } from "@/shared/components/states"
import { Button } from "@/shared/ui/button"
import { Input } from "@/shared/ui/input"
import { Label } from "@/shared/ui/label"
import { Textarea } from "@/shared/ui/textarea"
import { useI18n } from "@/shared/i18n"
import { config } from "@/shared/lib/config"
import { errorMessage } from "@/shared/lib/http"
import { organizationsApi } from "../../shared/api"
import { useCurrentOrg, useOrg } from "../../shared/org-context"
import { PlanCard } from "../../shared/sales-plan"

/** Public profile of the organization (shown on its storefront page and on every event). */
export function SettingsPage() {
  const org = useCurrentOrg()
  const { can } = useOrg()
  const { t } = useI18n()
  const queryClient = useQueryClient()
  const [name, setName] = useState(org.name)
  const [description, setDescription] = useState(org.description ?? "")
  useEffect(() => {
    setName(org.name)
    setDescription(org.description ?? "")
  }, [org])

  const save = useMutation({
    mutationFn: () => organizationsApi.update(org.id, { name: name.trim(), description: description.trim() || null }),
    onSuccess: () => {
      toast.success(t("studio.settingsSaved"))
      void queryClient.invalidateQueries({ queryKey: ["organization", org.id] })
      void queryClient.invalidateQueries({ queryKey: ["organizations", "mine"] })
    },
    onError: (error) => toast.error(errorMessage(error))
  })

  return (
    <div className="max-w-2xl">
      <PageHeader
        eyebrow={org.name}
        title={t("studio.settingsTitle")}
        actions={
          <div className="flex flex-wrap gap-2">
            <Button asChild variant="outline">
              <Link to="/brand">
                <Palette /> {t("studio.settingsCustomizeLanding")}
              </Link>
            </Button>
            <Button asChild variant="outline">
              <a href={`${config.storefrontUrl}/o/${org.slug}`} target="_blank" rel="noopener noreferrer">
                <ExternalLink /> {t("studio.settingsPublicPage")}
              </a>
            </Button>
          </div>
        }
      />
      <form
        className="space-y-5 rounded-lg border-2 border-border-strong bg-card p-6"
        onSubmit={(e) => {
          e.preventDefault()
          if (name.trim()) save.mutate()
        }}
      >
        <div className="space-y-1.5">
          <Label htmlFor="org-name">{t("studio.settingsName")}</Label>
          <Input id="org-name" maxLength={120} value={name} onChange={(e) => setName(e.target.value)} />
        </div>
        <div className="space-y-1.5">
          <Label htmlFor="org-handle">{t("studio.settingsHandle")}</Label>
          <Input id="org-handle" value={`/o/${org.slug}`} readOnly className="font-mono text-muted-foreground" />
        </div>
        <div className="space-y-1.5">
          <Label htmlFor="org-about">{t("studio.settingsAbout")}</Label>
          <Textarea id="org-about" rows={5} maxLength={2000} value={description} onChange={(e) => setDescription(e.target.value)} placeholder={t("studio.settingsAboutPlaceholder")} />
        </div>
        <Button type="submit" variant="volt" disabled={save.isPending || !name.trim()}>
          <Save /> {save.isPending ? t("common.saving") : t("studio.settingsSaveProfile")}
        </Button>
      </form>
      {can("ManageEvents") && (
        <div className="mt-6">
          <PlanCard organizationId={org.id} />
        </div>
      )}
    </div>
  )
}
