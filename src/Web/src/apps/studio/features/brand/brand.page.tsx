import { useEffect, useState } from "react"
import { useMutation, useQueryClient } from "@tanstack/react-query"
import { toast } from "sonner"
import { ExternalLink, Save } from "lucide-react"

import { PageHeader } from "@/shared/components/states"
import { Button } from "@/shared/ui/button"
import { useI18n } from "@/shared/i18n"
import { config } from "@/shared/lib/config"
import { errorMessage } from "@/shared/lib/http"
import { organizationsApi } from "../../shared/api"
import { useCurrentOrg } from "../../shared/org-context"
import { PageDesigner } from "../../shared/page-designer"
import { contrastRatio, isHex, type OrganizationDesignState } from "../../shared/design"
import type { Organization } from "../../shared/types"

function designFromOrg(org: Organization): OrganizationDesignState {
  return {
    layout: org.layout,
    typeface: org.typeface,
    texture: org.texture,
    surfaceStyle: org.surfaceStyle,
    cornerStyle: org.cornerStyle,
    ornamentStyle: org.ornamentStyle,
    headlineStyle: org.headlineStyle,
    eventListStyle: org.eventListStyle,
    accentColor: org.accentColor ?? "#D7FF3C",
    backgroundColor: org.backgroundColor ?? "#F4EFE4",
    foregroundColor: org.foregroundColor ?? "#121210",
    usePalette: Boolean(org.backgroundColor && org.foregroundColor),
    darkAccentColor: org.darkAccentColor ?? org.accentColor ?? "#D7FF3C",
    darkBackgroundColor: org.darkBackgroundColor ?? "#121210",
    darkForegroundColor: org.darkForegroundColor ?? "#F4EFE4",
    useDarkPalette: Boolean(org.darkBackgroundColor && org.darkForegroundColor),
    tagline: org.tagline ?? "",
    heroBannerUrl: org.heroBannerUrl ?? "",
    logoUrl: org.logoUrl ?? "",
    websiteUrl: org.websiteUrl ?? "",
    location: org.location ?? ""
  }
}

/** Brand & landing page designer for an organization's public `/o/:slug` storefront. */
export function BrandPage() {
  const org = useCurrentOrg()
  const { t } = useI18n()
  const queryClient = useQueryClient()
  const [design, setDesign] = useState<OrganizationDesignState>(() => designFromOrg(org))

  useEffect(() => {
    setDesign(designFromOrg(org))
  }, [org])

  const patchDesign = (patch: Partial<OrganizationDesignState>) => setDesign((prev) => ({ ...prev, ...patch }))

  const lightRatio = design.usePalette ? contrastRatio(design.backgroundColor, design.foregroundColor) : null
  const darkRatio = design.usePalette && design.useDarkPalette ? contrastRatio(design.darkBackgroundColor, design.darkForegroundColor) : null
  const paletteOk =
    (!design.usePalette || (lightRatio !== null && lightRatio >= 4.5)) &&
    (!design.usePalette || !design.useDarkPalette || (darkRatio !== null && darkRatio >= 4.5))

  const save = useMutation({
    mutationFn: () =>
      organizationsApi.updateAppearance(org.id, {
        layout: design.layout,
        typeface: design.typeface,
        texture: design.texture,
        surfaceStyle: design.surfaceStyle,
        cornerStyle: design.cornerStyle,
        ornamentStyle: design.ornamentStyle,
        headlineStyle: design.headlineStyle,
        eventListStyle: design.eventListStyle,
        accentColor: isHex(design.accentColor) ? design.accentColor : null,
        backgroundColor: design.usePalette ? design.backgroundColor : null,
        foregroundColor: design.usePalette ? design.foregroundColor : null,
        darkAccentColor: design.usePalette && design.useDarkPalette && isHex(design.darkAccentColor) ? design.darkAccentColor : null,
        darkBackgroundColor: design.usePalette && design.useDarkPalette ? design.darkBackgroundColor : null,
        darkForegroundColor: design.usePalette && design.useDarkPalette ? design.darkForegroundColor : null,
        tagline: design.tagline.trim() || null,
        heroBannerUrl: design.heroBannerUrl.trim() || null,
        logoUrl: design.logoUrl.trim() || null,
        websiteUrl: design.websiteUrl.trim() || null,
        location: design.location.trim() || null
      }),
    onSuccess: () => {
      toast.success(t("studio.brandSaved"))
      void queryClient.invalidateQueries({ queryKey: ["organization", org.id] })
    },
    onError: (error) => toast.error(errorMessage(error))
  })

  return (
    <div className="space-y-6">
      <PageHeader
        eyebrow={org.name}
        title={t("studio.brandTitle")}
        description={t("studio.brandDescription")}
        actions={
          <div className="flex flex-wrap gap-2">
            <Button asChild variant="outline">
              <a href={`${config.storefrontUrl}/o/${org.slug}`} target="_blank" rel="noopener noreferrer">
                <ExternalLink /> {t("studio.brandViewPublic")}
              </a>
            </Button>
            <Button variant="volt" disabled={save.isPending || !paletteOk} onClick={() => save.mutate()}>
              <Save /> {save.isPending ? t("common.saving") : t("studio.brandSave")}
            </Button>
          </div>
        }
      />

      <section className="rounded-lg border-2 border-border-strong bg-card p-5 sm:p-6">
        <PageDesigner mode="organization" title={org.name} design={design} onChange={patchDesign} paletteOk={paletteOk} />
      </section>
    </div>
  )
}
