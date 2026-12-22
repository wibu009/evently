import { useEffect, useMemo, useState } from "react"
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { toast } from "sonner"
import { AlertTriangle, BadgeCheck, FileSignature, Save, ShieldCheck } from "lucide-react"

import { ErrorState, LoadingState, PageHeader } from "@/shared/components/states"
import { Button } from "@/shared/ui/button"
import { Input } from "@/shared/ui/input"
import { Label } from "@/shared/ui/label"
import { Textarea } from "@/shared/ui/textarea"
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
function taxIdHint(country: string, type: SellerEntityType): { label: string; hint: string; required: boolean } {
  if (country === "VN") {
    return {
      label: "Tax code (MST)",
      hint: type === "Business" ? "Your company's tax code." : "Your personal tax code (or citizen ID number used as tax code). Evently withholds tax on your sales and files it for you.",
      required: true
    }
  }

  if (EU.has(country)) {
    return { label: "Tax / VAT number", hint: "Your VAT ID if you're VAT-registered, otherwise your national tax number.", required: type === "Business" }
  }

  return { label: "Tax identification number", hint: "Required for businesses. Individuals may leave it empty where their country doesn't issue one.", required: type === "Business" }
}

/**
 * The seller of record. Evently is the marketplace; the organization legally sells the tickets, so its legal identity
 * goes on every fan receipt and statement. Paid tickets can't go on sale until this is complete and an owner has
 * accepted the seller agreement.
 */
export function LegalPage() {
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
      toast.success("Seller details saved")
      refresh()
    },
    onError: (error) => toast.error(errorMessage(error))
  })

  const accept = useMutation({
    mutationFn: () => organizationsApi.acceptSellerAgreement(org.id, agreement.data!.version, agreement.data!.textSha256),
    onSuccess: () => {
      toast.success("Seller agreement accepted", { description: "Paid tickets can go on sale." })
      setAgreed(false)
      refresh()
    },
    onError: (error) => toast.error(errorMessage(error))
  })

  const tax = taxIdHint(countryCode, entityType)
  const countryList = useMemo(() => countries(), [])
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
        title="Legal & tax"
        description="You are the seller of your tickets; Evently is the marketplace. These details go on every fan receipt and on your statements."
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
          <p className="font-bold">{data.canSellPaidTickets ? "Ready to sell paid tickets" : "Paid tickets are on hold"}</p>
          <p className="text-sm text-muted-foreground">
            {data.canSellPaidTickets
              ? `Seller agreement ${data.acceptedAgreementVersion} accepted${data.agreementAcceptedAtUtc ? ` on ${formatDateTime(data.agreementAcceptedAtUtc)}` : ""}.`
              : !data.seller
                ? "Add the seller's legal details, then an owner accepts the seller agreement."
                : "An owner needs to accept the current seller agreement."}
          </p>
        </div>
      </div>

      <section aria-labelledby="seller-heading">
        <h2 id="seller-heading" className="text-display mb-4 text-3xl uppercase">
          Seller of record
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
                Only an owner can change who the seller is (type, name, country, tax number, VAT). You can correct the address, billing email and
                time zone.
              </p>
            )}
            <div className="space-y-1.5">
              <span className="text-sm font-medium">Who sells the tickets</span>
              <div className="grid gap-2 sm:grid-cols-2" role="radiogroup" aria-label="Seller type">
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
                      <span className="block font-semibold">{type === "Business" ? "A registered business" : "A private individual"}</span>
                      <span className="text-xs text-muted-foreground">
                        {type === "Business" ? "Company, association, sole trader with a registration." : "A person organizing events in their own name."}
                      </span>
                    </span>
                  </label>
                ))}
              </div>
            </div>

            <div className="space-y-1.5">
              <Label htmlFor="legal-name">{entityType === "Business" ? "Registered company name" : "Full legal name (as on ID)"}</Label>
              <Input id="legal-name" required maxLength={200} value={legalName} onChange={(e) => setLegalName(e.target.value)} />
            </div>

            <div className="grid gap-5 sm:grid-cols-2">
              <div className="space-y-1.5">
                <Label htmlFor="country">Country of establishment</Label>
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
                  {tax.label}
                  {tax.required ? "" : " (optional)"}
                </Label>
                <Input id="tax-id" required={tax.required} maxLength={40} value={taxId} onChange={(e) => setTaxId(e.target.value)} className="font-mono" />
                <p className="text-xs text-muted-foreground">{tax.hint}</p>
              </div>
            </div>

            <label className="flex items-start gap-3 text-sm">
              <input type="checkbox" className="mt-1" checked={vatRegistered} onChange={(e) => setVatRegistered(e.target.checked)} />
              <span>
                <span className="font-semibold">The seller charges VAT on its sales.</span>
                <span className="block text-xs text-muted-foreground">Ticket prices are then treated as including your VAT, which you declare yourself.</span>
              </span>
            </label>
          </fieldset>

          <fieldset disabled={!canEdit} className="space-y-5">
            <div className="space-y-1.5">
              <Label htmlFor="address">Registered address</Label>
              <Textarea id="address" required rows={3} maxLength={300} value={address} onChange={(e) => setAddress(e.target.value)} />
            </div>

            <div className="space-y-1.5">
              <Label htmlFor="billing-email">Billing email</Label>
              <Input id="billing-email" type="email" required maxLength={254} value={billingEmail} onChange={(e) => setBillingEmail(e.target.value)} />
              <p className="text-xs text-muted-foreground">Statements and Evently's fee invoices go here.</p>
            </div>

            <div className="space-y-1.5">
              <Label htmlFor="time-zone">Accounting time zone</Label>
              <select
                id="time-zone"
                className="h-10 w-full rounded-md border-2 border-input bg-background px-3 text-sm"
                value={timeZone}
                onChange={(e) => setTimeZone(e.target.value)}
              >
                <option value="">Default for the country</option>
                {zoneList.map((zone) => (
                  <option key={zone} value={zone}>
                    {zone.replaceAll("_", " ")}
                  </option>
                ))}
              </select>
              <p className="text-xs text-muted-foreground">Your statement months start at midnight in this zone, so they match your tax periods.</p>
            </div>
          </fieldset>

          {identityChanged && acceptedCurrent && (
            <p className="flex items-start gap-2 rounded-md border-2 border-flare/60 bg-flare/10 p-3 text-sm" role="alert">
              <AlertTriangle className="mt-0.5 size-4 shrink-0 text-flare" />
              Changing who the seller is withdraws the accepted agreement. Paid sales pause until an owner accepts it again for the new seller.
            </p>
          )}

          {canEdit ? (
            <Button type="submit" variant="volt" disabled={save.isPending || (!isOwner && !saved)}>
              <Save /> {save.isPending ? "Saving…" : "Save seller details"}
            </Button>
          ) : (
            <p className="text-sm text-muted-foreground">Owners and finance members can change these details.</p>
          )}
        </form>
      </section>

      <section aria-labelledby="agreement-heading" className="mt-12">
        <h2 id="agreement-heading" className="text-display mb-1 text-3xl uppercase">
          Seller agreement
        </h2>
        <p className="mb-4 font-mono text-xs break-all text-muted-foreground">
          Version {agreement.data?.version ?? data.currentAgreementVersion} · draft pending legal review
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
              Accepted for {data.seller?.legalName ?? org.name}
              {data.agreementAcceptedAtUtc ? ` on ${formatDateTime(data.agreementAcceptedAtUtc)}` : ""}.
            </p>
          ) : versionMismatch ? (
            <p className="text-sm text-destructive">This page is out of date. Reload to see the current agreement.</p>
          ) : !isOwner ? (
            <p className="text-sm text-muted-foreground">An owner of {org.name} accepts the agreement.</p>
          ) : !data.seller ? (
            <p className="text-sm text-muted-foreground">Save the seller's legal details first.</p>
          ) : (
            <div className="space-y-4">
              <label className="flex items-start gap-3 text-sm">
                <input type="checkbox" className="mt-1" checked={agreed} onChange={(e) => setAgreed(e.target.checked)} />
                <span>
                  I accept the seller agreement on behalf of <strong>{data.seller.legalName}</strong> and confirm I'm authorised to do so.
                </span>
              </label>
              <Button variant="volt" disabled={!agreed || accept.isPending || !agreement.data} onClick={() => accept.mutate()}>
                <FileSignature /> {accept.isPending ? "Recording…" : "Accept seller agreement"}
              </Button>
              <p className="text-xs text-muted-foreground">We keep a permanent record of the exact text (version and fingerprint), your account, the time, your network address and browser as evidence of acceptance.</p>
            </div>
          )}
        </div>
      </section>
    </div>
  )
}
