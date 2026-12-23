import { useEffect, useRef, useState } from "react"
import { useSearchParams } from "react-router"
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { toast } from "sonner"
import { AlertTriangle, ArrowUpRight, Clock, Copy, CreditCard, KeyRound, Landmark, QrCode, RefreshCw, ShieldCheck, Trash2 } from "lucide-react"

import { EmptyState, ErrorState, LoadingState, StatusBadge } from "@/shared/components/states"
import { useI18n } from "@/shared/i18n"
import { CURRENCIES } from "@/shared/lib/currencies"
import { formatDateTime } from "@/shared/lib/format"
import { errorMessage } from "@/shared/lib/http"
import { Button } from "@/shared/ui/button"
import { Dialog, DialogContent, DialogDescription, DialogFooter, DialogHeader, DialogTitle, DialogTrigger } from "@/shared/ui/dialog"
import { Input } from "@/shared/ui/input"
import { Label } from "@/shared/ui/label"
import { paymentConnectionsApi } from "../../shared/api"
import type { GatewayCredentialsBody, PaymentConnection } from "../../shared/types"

const PROVIDER_ENUM = { fake: 0, payos: 2 } as const

function useProviderName() {
  const { t } = useI18n()
  const names: Record<string, string> = {
    "stripe-connect": "Stripe",
    stripe: t("studio.gateways.names.stripeKeys"),
    payos: "PayOS · VietQR",
    fake: t("studio.gateways.names.fake")
  }
  return (connection: PaymentConnection) => names[connection.provider] ?? connection.displayLabel
}

/** When a new gateway takes over the money, or null when it already does. */
function takesOverAt(connection: PaymentConnection): string | null {
  const at = connection.activeFromUtc
  return connection.status === "Active" && at && new Date(at).getTime() > Date.now() ? formatDateTime(at) : null
}

function useConnectionsInvalidation(orgId: string) {
  const queryClient = useQueryClient()
  return () => void queryClient.invalidateQueries({ queryKey: ["payment-connections", orgId] })
}

/* ------------------------------------------------------------------ Stripe Connect */

function useStartStripe(orgId: string) {
  return useMutation({
    mutationFn: () => paymentConnectionsApi.startStripeConnect(orgId),
    // Stripe collects the seller's identity and bank account on its own pages.
    onSuccess: (link) => window.location.assign(link.onboardingUrl),
    onError: (error) => toast.error(errorMessage(error))
  })
}

/** Handles the seller's return from Stripe (?stripe=return|refresh&connection=…). */
function useStripeReturn(orgId: string) {
  const { t } = useI18n()
  const [params, setParams] = useSearchParams()
  const invalidate = useConnectionsInvalidation(orgId)
  const start = useStartStripe(orgId)
  const handled = useRef(false)
  const refresh = useMutation({
    mutationFn: (connectionId: string) => paymentConnectionsApi.refreshStripeConnect(orgId, connectionId),
    onSuccess: (connection) => {
      const at = takesOverAt(connection)
      if (at) {
        toast.info(t("studio.gateways.waiting", { at }), { description: t("studio.gateways.waitingWhy") })
      } else if (connection.status === "Active") {
        toast.success(t("studio.gateways.connected"), { description: t("studio.gateways.connectedDesc") })
      } else {
        toast.info(t("studio.gateways.almost"), { description: connection.lastError ?? t("studio.gateways.almostDesc") })
      }
      invalidate()
    },
    onError: (error) => toast.error(errorMessage(error))
  })

  useEffect(() => {
    const state = params.get("stripe")
    const connectionId = params.get("connection")
    if (handled.current || !state || !connectionId) return
    handled.current = true
    setParams({}, { replace: true })
    // The onboarding link expired or was reused: Stripe asks for a fresh one.
    if (state === "refresh") start.mutate()
    else refresh.mutate(connectionId)
  }, [params, setParams, refresh, start])
}

/* ------------------------------------------------------------------ PayOS wizard */

function PayOsSetupDialog({ orgId }: { orgId: string }) {
  const { t } = useI18n()
  const invalidate = useConnectionsInvalidation(orgId)
  const [open, setOpen] = useState(false)
  const [clientId, setClientId] = useState("")
  const [apiKey, setApiKey] = useState("")
  const [checksumKey, setChecksumKey] = useState("")

  const connect = useMutation({
    mutationFn: () =>
      paymentConnectionsApi.create(orgId, {
        provider: PROVIDER_ENUM.payos,
        mode: 1,
        displayLabel: "PayOS",
        supportedCurrencies: ["VND"],
        credentials: { clientId: clientId.trim(), apiKey: apiKey.trim(), checksumKey: checksumKey.trim() }
      }),
    onSuccess: (created) => {
      const at = takesOverAt(created)
      toast.success(t("studio.gateways.payosConnected"), {
        description: at
          ? t("studio.gateways.waiting", { at })
          : created.payoutDestination ? t("studio.gateways.goesTo", { account: created.payoutDestination }) : t("studio.gateways.goesToBank")
      })
      setClientId("")
      setApiKey("")
      setChecksumKey("")
      setOpen(false)
      invalidate()
    },
    onError: (error) => toast.error(errorMessage(error, t("studio.gateways.payosRefused")))
  })

  const ready = clientId.trim() && apiKey.trim() && checksumKey.trim()

  return (
    <Dialog open={open} onOpenChange={setOpen}>
      <DialogTrigger asChild>
        <Button variant="outline">
          <QrCode /> {t("studio.gateways.setUp")}
        </Button>
      </DialogTrigger>
      <DialogContent className="sm:max-w-lg">
        <DialogHeader>
          <DialogTitle className="font-display text-2xl font-extrabold tracking-tight uppercase">{t("studio.gateways.setUp")}</DialogTitle>
          <DialogDescription>{t("studio.gateways.setUpDesc")}</DialogDescription>
        </DialogHeader>
        <ol className="space-y-4 text-sm">
          <li className="flex gap-3">
            <StepNumber n={1} />
            <div>
              <p className="font-semibold">{t("studio.gateways.step1")}</p>
              <p className="text-muted-foreground">
                {t("studio.gateways.step1Desc")}{" "}
                <a href="https://my.payos.vn" target="_blank" rel="noreferrer" className="font-semibold text-foreground underline underline-offset-2">
                  my.payos.vn
                </a>
              </p>
            </div>
          </li>
          <li className="flex gap-3">
            <StepNumber n={2} />
            <div>
              <p className="font-semibold">{t("studio.gateways.step2")}</p>
              <p className="text-muted-foreground">{t("studio.gateways.step2Desc")}</p>
            </div>
          </li>
          <li className="flex gap-3">
            <StepNumber n={3} />
            <div className="w-full space-y-3">
              <p className="font-semibold">{t("studio.gateways.step3")}</p>
              <div>
                <Label htmlFor="po-cid">Client ID</Label>
                <Input id="po-cid" autoComplete="off" value={clientId} onChange={(e) => setClientId(e.target.value)} className="mt-1 font-mono" />
              </div>
              <div>
                <Label htmlFor="po-api">API key</Label>
                <Input id="po-api" type="password" autoComplete="off" value={apiKey} onChange={(e) => setApiKey(e.target.value)} className="mt-1 font-mono" />
              </div>
              <div>
                <Label htmlFor="po-chk">{t("studio.gateways.checksum")}</Label>
                <Input id="po-chk" type="password" autoComplete="off" value={checksumKey} onChange={(e) => setChecksumKey(e.target.value)} className="mt-1 font-mono" />
              </div>
              <p className="text-xs text-muted-foreground">{t("studio.gateways.autoSetup")}</p>
            </div>
          </li>
        </ol>
        <DialogFooter>
          <Button variant="volt" disabled={connect.isPending || !ready} onClick={() => connect.mutate()}>
            <ShieldCheck /> {connect.isPending ? t("studio.gateways.checkingPayos") : t("studio.gateways.connectPayos")}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  )
}

function StepNumber({ n }: { n: number }) {
  return <span className="grid size-6 shrink-0 place-items-center rounded-full bg-foreground font-mono text-xs font-bold text-background">{n}</span>
}

/* ------------------------------------------------------------------ chooser */

function ConnectChooser({ orgId, sellerCountry }: { orgId: string; sellerCountry?: string }) {
  const { t } = useI18n()
  const options = useQuery({ queryKey: ["payment-provider-options", orgId], queryFn: ({ signal }) => paymentConnectionsApi.options(orgId, signal) })
  const start = useStartStripe(orgId)
  const invalidate = useConnectionsInvalidation(orgId)
  const isVn = sellerCountry?.toUpperCase() === "VN"
  const fake = useMutation({
    mutationFn: () =>
      paymentConnectionsApi.create(orgId, {
        provider: PROVIDER_ENUM.fake,
        mode: 0,
        displayLabel: "Local test gateway",
        supportedCurrencies: CURRENCIES.map((c) => c.code),
        credentials: { apiKey: "fake_local_key", webhookSecret: "whsec_fake_default" }
      }),
    onSuccess: () => {
      toast.success(t("studio.gateways.fakeConnected"))
      invalidate()
    },
    onError: (error) => toast.error(errorMessage(error))
  })

  if (!options.data) return null

  return (
    <div className="grid gap-4 md:grid-cols-2">
      {options.data.payOs && (
        <div className={`rounded-lg border-2 bg-card p-5 ${isVn ? "border-volt" : "border-border-strong"}`}>
          <QrCode className="size-6" />
          <h3 className="mt-3 font-display text-xl font-extrabold">PayOS · VietQR</h3>
          <p className="mt-1 text-sm text-muted-foreground">{t("studio.gateways.payosPitch")}</p>
          <div className="mt-4">
            <PayOsSetupDialog orgId={orgId} />
          </div>
        </div>
      )}
      {options.data.stripeConnect && (
        <div className={`rounded-lg border-2 bg-card p-5 ${isVn ? "border-border-strong" : "border-volt"}`}>
          <CreditCard className="size-6" />
          <h3 className="mt-3 font-display text-xl font-extrabold">Stripe</h3>
          <p className="mt-1 text-sm text-muted-foreground">
            {t("studio.gateways.stripePitch")}
          </p>
          {isVn && <p className="mt-2 text-xs text-muted-foreground">{t("studio.gateways.stripeNoVn")}</p>}
          <Button variant="volt" className="mt-4" disabled={start.isPending} onClick={() => start.mutate()}>
            {start.isPending ? t("studio.gateways.openingStripe") : t("studio.gateways.connectStripe")} <ArrowUpRight />
          </Button>
        </div>
      )}
      {options.data.fake && import.meta.env.DEV && (
        <div className="rounded-lg border-2 border-dashed border-border p-5 md:col-span-2">
          <p className="text-sm text-muted-foreground">{t("studio.gateways.fakePitch")}</p>
          <Button variant="ghost" size="sm" className="mt-2" disabled={fake.isPending} onClick={() => fake.mutate()}>
            {t("studio.gateways.connectFake")}
          </Button>
        </div>
      )}
    </div>
  )
}

/* ------------------------------------------------------------------ connection cards */

function RotateDialog({ orgId, connection }: { orgId: string; connection: PaymentConnection }) {
  const { t } = useI18n()
  const invalidate = useConnectionsInvalidation(orgId)
  const [open, setOpen] = useState(false)
  const [clientId, setClientId] = useState("")
  const [apiKey, setApiKey] = useState("")
  const [checksumKey, setChecksumKey] = useState("")

  const rotate = useMutation({
    mutationFn: () => {
      const credentials: GatewayCredentialsBody =
        connection.provider === "payos"
          ? { clientId: clientId.trim(), apiKey: apiKey.trim(), checksumKey: checksumKey.trim() }
          : { apiKey: apiKey.trim() || "fake_rotated_key", webhookSecret: "whsec_rotated" }
      return paymentConnectionsApi.rotate(orgId, connection.id, credentials)
    },
    onSuccess: () => {
      toast.success(t("studio.gateways.keysReplaced"), { description: t("studio.gateways.keysReplacedDesc") })
      setOpen(false)
      invalidate()
    },
    onError: (error) => toast.error(errorMessage(error))
  })

  return (
    <Dialog open={open} onOpenChange={setOpen}>
      <DialogTrigger asChild>
        <Button variant="outline" size="sm">
          <KeyRound /> {t("studio.gateways.replaceKeys")}
        </Button>
      </DialogTrigger>
      <DialogContent className="sm:max-w-md">
        <DialogHeader>
          <DialogTitle className="font-display text-2xl font-extrabold uppercase">{t("studio.gateways.replaceKeys")}</DialogTitle>
          <DialogDescription>{t("studio.gateways.replaceKeysDesc")}</DialogDescription>
        </DialogHeader>
        <div className="space-y-3">
          {connection.provider === "payos" && (
            <div>
              <Label htmlFor="rot-cid">Client ID</Label>
              <Input id="rot-cid" value={clientId} onChange={(e) => setClientId(e.target.value)} className="mt-1 font-mono" />
            </div>
          )}
          <div>
            <Label htmlFor="rot-api">API key</Label>
            <Input id="rot-api" type="password" value={apiKey} onChange={(e) => setApiKey(e.target.value)} className="mt-1 font-mono" />
          </div>
          {connection.provider === "payos" && (
            <div>
              <Label htmlFor="rot-chk">{t("studio.gateways.checksum")}</Label>
              <Input id="rot-chk" type="password" value={checksumKey} onChange={(e) => setChecksumKey(e.target.value)} className="mt-1 font-mono" />
            </div>
          )}
        </div>
        <DialogFooter>
          <Button variant="volt" disabled={rotate.isPending} onClick={() => rotate.mutate()}>
            {rotate.isPending ? t("studio.gateways.checking") : t("studio.gateways.replaceKeys")}
          </Button>
        </DialogFooter>
      </DialogContent>
    </Dialog>
  )
}

function ConnectionCard({ orgId, conn, canManage }: { orgId: string; conn: PaymentConnection; canManage: boolean }) {
  const { t } = useI18n()
  const providerName = useProviderName()
  const invalidate = useConnectionsInvalidation(orgId)
  const start = useStartStripe(orgId)
  const isConnect = conn.provider === "stripe-connect"
  const verify = useMutation({
    mutationFn: () => paymentConnectionsApi.verify(orgId, conn.id),
    onSuccess: (updated) => {
      toast.success(updated.status === "Active" ? t("studio.gateways.works") : t("studio.gateways.checked"), { description: updated.lastError ?? undefined })
      invalidate()
    },
    onError: (error) => {
      toast.error(errorMessage(error))
      invalidate()
    }
  })
  const disable = useMutation({
    mutationFn: () => paymentConnectionsApi.disable(orgId, conn.id),
    onSuccess: () => {
      toast.success(t("studio.gateways.disabled"))
      invalidate()
    },
    onError: (error) => toast.error(errorMessage(error))
  })

  const copyWebhook = async () => {
    try {
      await navigator.clipboard.writeText(conn.webhookUrl)
      toast.success(t("studio.gateways.urlCopied"))
    } catch {
      toast.error(t("studio.gateways.copyFailed"))
    }
  }

  const live = conn.status !== "Disabled"
  const startsAt = takesOverAt(conn)

  return (
    <article className="rounded-lg border-2 border-border-strong bg-card p-5">
      <div className="flex flex-wrap items-start justify-between gap-4">
        <div className="min-w-0 space-y-1">
          <div className="flex flex-wrap items-center gap-2">
            {isConnect ? <CreditCard className="size-4 text-flare" /> : <QrCode className="size-4 text-flare" />}
            <h3 className="font-display text-xl font-extrabold">{providerName(conn)}</h3>
            <StatusBadge status={conn.status} />
            {conn.mode === "Test" && <span className="rounded-full border border-border-strong px-2 py-0.5 font-mono text-[10px] font-bold uppercase">{t("studio.gateways.testMode")}</span>}
          </div>
          {conn.payoutDestination && (
            <p className="flex items-center gap-1.5 text-sm">
              <Landmark className="size-4 text-muted-foreground" /> {t("studio.gateways.moneyTo")} <strong>{conn.payoutDestination}</strong>
            </p>
          )}
        </div>
        {canManage && live && (
          <div className="flex flex-wrap items-center gap-2">
            <Button variant="outline" size="sm" disabled={verify.isPending} onClick={() => verify.mutate()}>
              <RefreshCw /> {t("studio.gateways.check")}
            </Button>
            {!isConnect && <RotateDialog orgId={orgId} connection={conn} />}
            <Button variant="ghost" size="sm" className="text-destructive" disabled={disable.isPending} onClick={() => disable.mutate()}>
              <Trash2 /> {startsAt ? t("studio.gateways.cancelChange") : t("studio.gateways.disable")}
            </Button>
          </div>
        )}
      </div>

      {startsAt && (
        <p className="mt-4 flex items-start gap-2 rounded-md border-2 border-warning/60 bg-warning/10 px-3 py-2 text-sm">
          <Clock className="mt-0.5 size-4 shrink-0" />
          <span>
            <strong>{t("studio.gateways.waiting", { at: startsAt })}</strong> {t("studio.gateways.waitingWhy")}
          </span>
        </p>
      )}

      {isConnect && conn.status === "PendingVerification" && (
        <div className="mt-4 flex flex-wrap items-center justify-between gap-3 rounded-md bg-muted/60 px-3 py-2 text-sm">
          <span>{conn.lastError ?? t("studio.gateways.finishOnStripe")}</span>
          {canManage && (
            <Button size="sm" variant="volt" disabled={start.isPending} onClick={() => start.mutate()}>
              {t("studio.gateways.continueOnStripe")} <ArrowUpRight />
            </Button>
          )}
        </div>
      )}

      {conn.status === "NeedsAction" && conn.lastError && (
        <p className="mt-3 flex items-start gap-2 rounded-md border-2 border-destructive/50 bg-destructive/10 px-3 py-2 text-sm">
          <AlertTriangle className="mt-0.5 size-4 shrink-0 text-destructive" />
          <span>{conn.lastError}</span>
        </p>
      )}

      {!isConnect && live && !conn.webhookAutoRegistered && (
        <div className="mt-4 rounded-md border border-warning/60 bg-warning/10 px-3 py-2 text-xs">
          <p className="font-semibold">{t("studio.gateways.manualWebhook")}</p>
          <div className="mt-1 flex flex-wrap items-center justify-between gap-2">
            <code className="min-w-0 flex-1 font-mono break-all">{conn.webhookUrl}</code>
            <Button variant="ghost" size="sm" onClick={() => void copyWebhook()}>
              <Copy /> {t("studio.gateways.copy")}
            </Button>
          </div>
        </div>
      )}

      <details className="mt-4 text-xs text-muted-foreground">
        <summary className="cursor-pointer select-none">{t("studio.gateways.details")}</summary>
        <p className="mt-2">
          {t("studio.gateways.currencies")} <span className="font-mono text-foreground">{conn.supportedCurrencies.join(", ")}</span>
          {conn.keyHint && (
            <>
              {" "}
              · {t(isConnect ? "studio.gateways.account" : "studio.gateways.key")} <span className="font-mono">{conn.keyHint}</span>
            </>
          )}
          {!isConnect && <> · {t("studio.gateways.keyVersion", { n: conn.keyVersion })}</>}
          {conn.lastVerifiedAtUtc && <> · {t("studio.gateways.checkedAt", { at: formatDateTime(conn.lastVerifiedAtUtc) })}</>}
        </p>
      </details>
    </article>
  )
}

/** "Get paid": choose a gateway (Stripe in one click, PayOS in three steps) and see where the money goes. */
export function PaymentGateways({ orgId, sellerCountry, canManage }: { orgId: string; sellerCountry?: string; canManage: boolean }) {
  const { t } = useI18n()
  useStripeReturn(orgId)
  const connections = useQuery({ queryKey: ["payment-connections", orgId], queryFn: ({ signal }) => paymentConnectionsApi.list(orgId, signal) })

  if (connections.isPending) return <LoadingState rows={2} />
  if (connections.isError) return <ErrorState error={connections.error} onRetry={() => void connections.refetch()} />

  const visible = connections.data.filter((c) => c.status !== "Disabled")
  const hasActive = visible.some((c) => c.status === "Active")

  return (
    <div className="space-y-6">
      {visible.length > 0 && (
        <div className="space-y-4">
          {visible.map((conn) => (
            <ConnectionCard key={conn.id} orgId={orgId} conn={conn} canManage={canManage} />
          ))}
        </div>
      )}
      {canManage ? (
        <div>
          {hasActive && <h3 className="mb-3 font-display text-lg font-extrabold uppercase">{t("studio.gateways.addAnother")}</h3>}
          <ConnectChooser orgId={orgId} sellerCountry={sellerCountry} />
        </div>
      ) : (
        visible.length === 0 && <EmptyState title={t("studio.gateways.none")} description={t("studio.gateways.noneDesc")} />
      )}
    </div>
  )
}
