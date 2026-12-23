import { useEffect, useMemo, useState } from "react"
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { toast } from "sonner"
import { AlertTriangle, BadgeCheck, FileSignature, Save, ShieldCheck } from "lucide-react"

import { ErrorState, LoadingState, PageHeader } from "@/shared/components/states"
import { Button } from "@/shared/ui/button"
import { Input } from "@/shared/ui/input"
import { Label } from "@/shared/ui/label"
import { Textarea } from "@/shared/ui/textarea"
import { useI18n, type TranslationKey } from "@/shared/i18n"
import { countries } from "@/shared/lib/countries"
import { formatDateTime } from "@/shared/lib/format"
import { errorMessage } from "@/shared/lib/http"
import { cn } from "@/shared/lib/utils"
import { organizationsApi } from "../../shared/api"
import { useCurrentOrg, useOrg } from "../../shared/org-context"
import type { SellerEntityType } from "../../shared/types"

/** Every IANA zone the browser knows, for sellers in countries that span several. */
function timeZones(): string[] {
  try {
    return Intl.supportedValuesOf("timeZone")
  } catch {
    return ["UTC"]
  }
}

const EU = new Set("AT BE BG CY CZ DE DK EE ES FI FR GR HR HU IE IT LT LU LV MT NL PL PT RO SE SI SK".split(" "))

/** What the tax number is called where the seller is established. */
function taxIdHint(country: string, type: SellerEntityType): { label: TranslationKey; hint: TranslationKey; required: boolean } {
  if (country === "VN") {
    return {
      label: "studio.legal.taxVn",
      hint: type === "Business" ? "studio.legal.taxVnBusiness" : "studio.legal.taxVnPerson",
      required: true
    }
  }

  if (EU.has(country)) {
    return { label: "studio.legal.taxEu", hint: "studio.legal.taxEuHint", required: type === "Business" }
  }

  return { label: "studio.legal.taxOther", hint: "studio.legal.taxOtherHint", required: type === "Business" }
}

/**
 * The seller of record. Evently is the marketplace; the organization legally sells the tickets, so its legal identity
 * goes on every fan receipt and statement. Paid tickets can't go on sale until this is complete and an owner has
 * accepted the seller agreement.
 */
export function LegalPage() {
  const { t, locale } = useI18n()
  const org = useCurrentOrg()
  const { can } = useOrg()
  const queryClient = useQueryClient()
  const canEdit = can("ManageFinance")
  const isOwner = can("ManageMembers")

  const profile = useQuery({ queryKey: ["seller", org.id], queryFn: ({ signal }) => organizationsApi.seller(org.id, signal) })
  const agreement = useQuery({ queryKey: ["seller-agreement"], queryFn: ({ signal }) => organizationsApi.sellerAgreement(signal), staleTime: 60_000 })

  const [entityType, setEntityType] = useState<SellerEntityType>("Business")
  const [legalName, setLegalName] = useState("")
  const [countryCode, setCountryCode] = useState("VN")
  const [taxId, setTaxId] = useState("")
  const [address, setAddress] = useState("")
  const [billingEmail, setBillingEmail] = useState("")
  const [vatRegistered, setVatRegistered] = useState(false)
  // Empty = the default zone of the seller's country, chosen by the server.
  const [timeZone, setTimeZone] = useState("")
  const [agreed, setAgreed] = useState(false)

  useEffect(() => {
    const s = profile.data?.seller
    if (!s) return
    setEntityType(s.entityType)
    setLegalName(s.legalName)
    setCountryCode(s.countryCode)
    setTaxId(s.taxId ?? "")
    setAddress(s.address)
    setBillingEmail(s.billingEmail)
    setVatRegistered(s.vatRegistered)
    setTimeZone(s.timeZone)
  }, [profile.data])

  const refresh = () => {
    void queryClient.invalidateQueries({ queryKey: ["seller", org.id] })
    void queryClient.invalidateQueries({ queryKey: ["organization", org.id] })
  }

  const save = useMutation({
    mutationFn: () =>
      organizationsApi.updateSeller(org.id, {
        entityType,
        legalName: legalName.trim(),
        countryCode,
        taxId: taxId.trim() || null,
        address: address.trim(),
        billingEmail: billingEmail.trim(),
        vatRegistered,
        timeZone: timeZone || null
      }),
    onSuccess: () => {
      toast.success(t("studio.legal.saved"))
      refresh()
    },
    onError: (error) => toast.error(errorMessage(error))
  })

  const accept = useMutation({
    mutationFn: () => organizationsApi.acceptSellerAgreement(org.id, agreement.data!.version, agreement.data!.textSha256),
    onSuccess: () => {
      toast.success(t("studio.legal.accepted"), { description: t("studio.legal.acceptedDesc") })
      setAgreed(false)
      refresh()
    },
    onError: (error) => toast.error(errorMessage(error))
  })

  const tax = taxIdHint(countryCode, entityType)
  const countryList = useMemo(() => countries(locale), [locale])
  const zoneList = useMemo(() => timeZones(), [])

  if (profile.isPending) return <LoadingState rows={4} />
  if (profile.isError) return <ErrorState error={profile.error} onRetry={() => void profile.refetch()} />

  const data = profile.data
  const acceptedCurrent = data.acceptedAgreementVersion === data.currentAgreementVersion
  const versionMismatch = agreement.data !== undefined && data.currentAgreementVersion !== agreement.data.version
  // The legal identity (who sells, name, country, tax number, VAT) is the owner's to set; changing it voids the
  // acceptance. Finance members can still correct the address, billing email and time zone.
  const canEditIdentity = canEdit && isOwner
  const saved = data.seller
  const identityChanged =
    saved !== null &&
    (saved.entityType !== entityType ||
      saved.legalName !== legalName.trim() ||
      saved.countryCode !== countryCode ||
      (saved.taxId ?? "") !== taxId.trim() ||
      saved.vatRegistered !== vatRegistered)

  return (
    <div className="max-w-3xl">
      <PageHeader
        eyebrow={org.name}
        title={t("studio.legal.title")}
        description={t("studio.legal.description")}
      />

      <div
        className={cn(
          "mb-8 flex items-start gap-3 rounded-lg border-2 p-4",
          data.canSellPaidTickets ? "border-sky/60 bg-sky/10" : "border-flare/60 bg-flare/10"
        )}
        role="status"
      >
        {data.canSellPaidTickets ? <ShieldCheck className="mt-0.5 size-5 shrink-0 text-sky" /> : <AlertTriangle className="mt-0.5 size-5 shrink-0 text-flare" />}
        <div>
          <p className="font-bold">{data.canSellPaidTickets ? t("studio.legal.ready") : t("studio.legal.onHold")}</p>
          <p className="text-sm text-muted-foreground">
            {data.canSellPaidTickets
              ? data.agreementAcceptedAtUtc
                ? t("studio.legal.acceptedVersionOn", { version: data.acceptedAgreementVersion ?? "", at: formatDateTime(data.agreementAcceptedAtUtc) })
                : t("studio.legal.acceptedVersion", { version: data.acceptedAgreementVersion ?? "" })
              : !data.seller
                ? t("studio.legal.needDetails")
                : t("studio.legal.needAccept")}
          </p>
        </div>
      </div>

      <section aria-labelledby="seller-heading">
        <h2 id="seller-heading" className="text-display mb-4 text-3xl uppercase">
          {t("studio.legal.seller")}
        </h2>
        <form
          className="space-y-5 rounded-lg border-2 border-border-strong bg-card p-6"
          onSubmit={(e) => {
            e.preventDefault()
            save.mutate()
          }}
        >
          <fieldset disabled={!canEditIdentity} className="space-y-5">
            {canEdit && !isOwner && (
              <p className="rounded-md border-2 border-border bg-muted p-3 text-xs text-muted-foreground">
                {t("studio.legal.ownerOnly")}
              </p>
            )}
            <div className="space-y-1.5">
              <span className="text-sm font-medium">{t("studio.legal.who")}</span>
              <div className="grid gap-2 sm:grid-cols-2" role="radiogroup" aria-label={t("studio.legal.type")}>
                {(["Business", "Individual"] as const).map((type) => (
                  <label
                    key={type}
                    className={cn(
                      "flex cursor-pointer items-start gap-3 rounded-md border-2 p-3",
                      entityType === type ? "border-border-strong bg-muted" : "border-border"
                    )}
                  >
                    <input type="radio" name="entity" className="mt-1" checked={entityType === type} onChange={() => setEntityType(type)} />
                    <span>
                      <span className="block font-semibold">{type === "Business" ? t("studio.legal.business") : t("studio.legal.individual")}</span>
                      <span className="text-xs text-muted-foreground">
                        {type === "Business" ? t("studio.legal.businessHint") : t("studio.legal.individualHint")}
                      </span>
                    </span>
                  </label>
                ))}
              </div>
            </div>

            <div className="space-y-1.5">
              <Label htmlFor="legal-name">{entityType === "Business" ? t("studio.legal.companyName") : t("studio.legal.fullName")}</Label>
              <Input id="legal-name" required maxLength={200} value={legalName} onChange={(e) => setLegalName(e.target.value)} />
            </div>

            <div className="grid gap-5 sm:grid-cols-2">
              <div className="space-y-1.5">
                <Label htmlFor="country">{t("studio.legal.country")}</Label>
                <select
                  id="country"
                  className="h-10 w-full rounded-md border-2 border-input bg-background px-3 text-sm"
                  value={countryCode}
                  onChange={(e) => setCountryCode(e.target.value)}
                >
                  {countryList.map((c) => (
                    <option key={c.code} value={c.code}>
                      {c.name}
                    </option>
                  ))}
                </select>
              </div>
              <div className="space-y-1.5">
                <Label htmlFor="tax-id">
                  {tax.required ? t(tax.label) : t("studio.legal.optional", { label: t(tax.label) })}
                </Label>
                <Input id="tax-id" required={tax.required} maxLength={40} value={taxId} onChange={(e) => setTaxId(e.target.value)} className="font-mono" />
                <p className="text-xs text-muted-foreground">{t(tax.hint)}</p>
              </div>
            </div>

            <label className="flex items-start gap-3 text-sm">
              <input type="checkbox" className="mt-1" checked={vatRegistered} onChange={(e) => setVatRegistered(e.target.checked)} />
              <span>
                <span className="font-semibold">{t("studio.legal.vat")}</span>
                <span className="block text-xs text-muted-foreground">{t("studio.legal.vatHint")}</span>
              </span>
            </label>
          </fieldset>

          <fieldset disabled={!canEdit} className="space-y-5">
            <div className="space-y-1.5">
              <Label htmlFor="address">{t("studio.legal.address")}</Label>
              <Textarea id="address" required rows={3} maxLength={300} value={address} onChange={(e) => setAddress(e.target.value)} />
            </div>

            <div className="space-y-1.5">
              <Label htmlFor="billing-email">{t("studio.legal.billingEmail")}</Label>
              <Input id="billing-email" type="email" required maxLength={254} value={billingEmail} onChange={(e) => setBillingEmail(e.target.value)} />
              <p className="text-xs text-muted-foreground">{t("studio.legal.billingEmailHint")}</p>
            </div>

            <div className="space-y-1.5">
              <Label htmlFor="time-zone">{t("studio.legal.timeZone")}</Label>
              <select
                id="time-zone"
                className="h-10 w-full rounded-md border-2 border-input bg-background px-3 text-sm"
                value={timeZone}
                onChange={(e) => setTimeZone(e.target.value)}
              >
                <option value="">{t("studio.legal.timeZoneDefault")}</option>
                {zoneList.map((zone) => (
                  <option key={zone} value={zone}>
                    {zone.replaceAll("_", " ")}
                  </option>
                ))}
              </select>
              <p className="text-xs text-muted-foreground">{t("studio.legal.timeZoneHint")}</p>
            </div>
          </fieldset>

          {identityChanged && acceptedCurrent && (
            <p className="flex items-start gap-2 rounded-md border-2 border-flare/60 bg-flare/10 p-3 text-sm" role="alert">
              <AlertTriangle className="mt-0.5 size-4 shrink-0 text-flare" />
              {t("studio.legal.voids")}
            </p>
          )}

          {canEdit ? (
            <Button type="submit" variant="volt" disabled={save.isPending || (!isOwner && !saved)}>
              <Save /> {save.isPending ? t("common.saving") : t("studio.legal.save")}
            </Button>
          ) : (
            <p className="text-sm text-muted-foreground">{t("studio.legal.readOnly")}</p>
          )}
        </form>
      </section>

      <section aria-labelledby="agreement-heading" className="mt-12">
        <h2 id="agreement-heading" className="text-display mb-1 text-3xl uppercase">
          {t("studio.legal.agreement")}
        </h2>
        <p className="mb-4 font-mono text-xs break-all text-muted-foreground">
          {t("studio.legal.agreementVersion", { version: agreement.data?.version ?? data.currentAgreementVersion })}
          {agreement.data && <> · SHA-256 {agreement.data.textSha256.slice(0, 16)}…</>}
        </p>

        {agreement.isError && <ErrorState error={agreement.error} onRetry={() => void agreement.refetch()} />}
        <ol className="space-y-4 rounded-lg border-2 border-border-strong bg-card p-6">
          {(agreement.data?.clauses ?? []).map((clause, i) => (
            <li key={clause.title} className="grid grid-cols-[2rem_1fr] gap-2">
              <span className="font-mono text-sm text-muted-foreground">{String(i + 1).padStart(2, "0")}</span>
              <div>
                <p className="font-bold">{clause.title}</p>
                <p className="text-sm text-muted-foreground">{clause.body}</p>
              </div>
            </li>
          ))}
        </ol>

        <div className="mt-4 rounded-lg border-2 border-border-strong bg-card p-5">
          {acceptedCurrent ? (
            <p className="flex items-start gap-2 text-sm">
              <BadgeCheck className="mt-0.5 size-4 shrink-0 text-sky" />
              {data.agreementAcceptedAtUtc
                ? t("studio.legal.acceptedForOn", { name: data.seller?.legalName ?? org.name, at: formatDateTime(data.agreementAcceptedAtUtc) })
                : t("studio.legal.acceptedFor", { name: data.seller?.legalName ?? org.name })}
            </p>
          ) : versionMismatch ? (
            <p className="text-sm text-destructive">{t("studio.legal.outdated")}</p>
          ) : !isOwner ? (
            <p className="text-sm text-muted-foreground">{t("studio.legal.ownerAccepts", { name: org.name })}</p>
          ) : !data.seller ? (
            <p className="text-sm text-muted-foreground">{t("studio.legal.saveFirst")}</p>
          ) : (
            <div className="space-y-4">
              <label className="flex items-start gap-3 text-sm">
                <input type="checkbox" className="mt-1" checked={agreed} onChange={(e) => setAgreed(e.target.checked)} />
                <span>
                  {t("studio.legal.agree", { name: data.seller.legalName })}
                </span>
              </label>
              <Button variant="volt" disabled={!agreed || accept.isPending || !agreement.data} onClick={() => accept.mutate()}>
                <FileSignature /> {accept.isPending ? t("studio.legal.recording") : t("studio.legal.accept")}
              </Button>
              <p className="text-xs text-muted-foreground">{t("studio.legal.evidence")}</p>
            </div>
          )}
        </div>
      </section>
    </div>
  )
}
