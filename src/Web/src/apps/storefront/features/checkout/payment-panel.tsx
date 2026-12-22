import { useEffect, useMemo, useRef, useState } from "react"
import { useMutation, useQuery, useQueryClient } from "@tanstack/react-query"
import { Elements, PaymentElement, useElements, useStripe } from "@stripe/react-stripe-js"
import { loadStripe, type Appearance, type Stripe } from "@stripe/stripe-js"
import { Building2, CreditCard, ExternalLink, FlaskConical, Lock, QrCode, RefreshCcw, ShieldCheck, XCircle } from "lucide-react"
import { toast } from "sonner"

import { Button } from "@/shared/ui/button"
import { Skeleton } from "@/shared/ui/skeleton"
import { formatMoney } from "@/shared/lib/format"
import { errorMessage } from "@/shared/lib/http"
import { cn } from "@/shared/lib/utils"
import { checkoutApi, paymentConfigurationQuery, type PaymentClientConfiguration, type PaymentSession, type PaymentStatus } from "./api"

const stripeLoaders = new Map<string, Promise<Stripe | null>>()

/**
 * One Stripe.js instance per publishable key and seller account (loadStripe must not run per render). Payments to a
 * seller's connected Stripe account are confirmed on that account, so Stripe.js is bound to it.
 */
function stripeFor(publishableKey: string, stripeAccount?: string | null) {
  const key = `${publishableKey}|${stripeAccount ?? ""}`
  let loader = stripeLoaders.get(key)
  if (!loader) {
    loader = loadStripe(publishableKey, stripeAccount ? { stripeAccount } : undefined)
    stripeLoaders.set(key, loader)
  }
  return loader
}

function readCssVar(name: string, fallback: string) {
  const value = getComputedStyle(document.documentElement).getPropertyValue(name).trim()
  return value || fallback
}

/** Maps Evently's design tokens onto Stripe's Appearance API so the iframe matches the page. */
function stripeAppearance(): Appearance {
  const dark = document.documentElement.classList.contains("dark")
  return {
    theme: dark ? "night" : "stripe",
    variables: {
      colorPrimary: dark ? "#d7ff3c" : "#121210",
      colorBackground: dark ? "#1c1c1a" : "#fbf8f1",
      colorText: dark ? "#f4efe4" : "#121210",
      colorDanger: "#e5484d",
      fontFamily: readCssVar("--font-sans", "Geist Variable, system-ui, sans-serif"),
      borderRadius: "8px",
      spacingUnit: "4px"
    },
    rules: {
      ".Input": { border: `2px solid ${dark ? "#3a3a36" : "#d8d2c4"}`, boxShadow: "none" },
      ".Input:focus": { border: `2px solid ${dark ? "#d7ff3c" : "#121210"}`, boxShadow: "none" },
      ".Label": { fontWeight: "600" }
    }
  }
}

export function resolvePaymentPanelMode(
  session: Pick<PaymentSession, "provider" | "publishableKey" | "testMode">,
  configuration?: PaymentClientConfiguration
): { kind: "stripe" | "payos" | "fake"; publishableKey: string | null; testMode: boolean } {
  const provider = session.provider.toLowerCase()
  if (provider === "stripe") {
    return {
      kind: "stripe",
      publishableKey: session.publishableKey ?? configuration?.publishableKey ?? null,
      testMode: session.testMode ?? configuration?.testMode ?? false
    }
  }
  if (provider === "payos") {
    return {
      kind: "payos",
      publishableKey: null,
      testMode: session.testMode ?? false
    }
  }
  return {
    kind: "fake",
    publishableKey: null,
    testMode: true
  }
}

function StripeForm({ session, onOutcome }: { session: PaymentSession; onOutcome: (status: PaymentStatus) => void }) {
  const stripe = useStripe()
  const elements = useElements()
  const [submitting, setSubmitting] = useState(false)
  const [message, setMessage] = useState<string | null>(null)

  const submit = async () => {
    if (!stripe || !elements) return
    setSubmitting(true)
    setMessage(null)

    // Card details go from this iframe straight to Stripe. 3-D Secure, if required, may
    // redirect away and come back to this order page (handled by the sync on mount).
    const { error } = await stripe.confirmPayment({
      elements,
      redirect: "if_required",
      confirmParams: { return_url: `${window.location.origin}/orders/${session.orderId}?payment=returned` }
    })

    if (error && error.type !== "card_error" && error.type !== "validation_error") {
      setMessage(error.message ?? "The payment could not be completed.")
    } else if (error) {
      setMessage(error.message ?? "Your card was declined.")
    }

    try {
      // Whatever the browser saw, the server asks Stripe for the truth.
      onOutcome(await checkoutApi.syncPayment(session.orderId))
    } catch (syncError) {
      setMessage(errorMessage(syncError))
    } finally {
      setSubmitting(false)
    }
  }

  return (
    <div className="space-y-4">
      <PaymentElement options={{ layout: "tabs" }} />
      {message && (
        <p role="alert" className="flex items-start gap-2 rounded-md border-2 border-destructive/50 bg-destructive/10 px-3 py-2 text-sm">
          <XCircle className="mt-0.5 size-4 shrink-0 text-destructive" /> {message}
        </p>
      )}
      <Button variant="volt" size="xl" className="w-full" disabled={!stripe || submitting} onClick={() => void submit()}>
        <Lock /> {submitting ? "Confirming…" : `Pay ${formatMoney(session.amount, session.currency)}`}
      </Button>
    </div>
  )
}

function PayOsGateway({ session, onOutcome }: { session: PaymentSession; onOutcome: (status: PaymentStatus) => void }) {
  const sync = useMutation({
    mutationFn: () => checkoutApi.syncPayment(session.orderId),
    onSuccess: onOutcome,
    onError: (error) => toast.error(errorMessage(error))
  })

  return (
    <div className="space-y-4">
      <div className="rounded-md border-2 border-border-strong bg-muted/40 p-4 text-sm">
        <p className="flex items-center gap-2 font-semibold">
          <QrCode className="size-4 text-flare" /> PayOS / VietQR checkout
        </p>
        <p className="mt-1 text-muted-foreground">
          Complete the bank transfer on the seller&apos;s PayOS checkout page, then verify payment status here.
        </p>
        {session.qrCodeData && (
          <p className="mt-2 break-all rounded border border-border bg-background p-2 font-mono text-[11px]">{session.qrCodeData}</p>
        )}
      </div>
      <div className="grid gap-2 sm:grid-cols-2">
        {session.checkoutUrl && (
          <Button asChild variant="volt" size="lg">
            <a href={session.checkoutUrl} target="_blank" rel="noreferrer noopener">
              <ExternalLink /> Open PayOS checkout
            </a>
          </Button>
        )}
        <Button variant="outline" size="lg" disabled={sync.isPending} onClick={() => sync.mutate()}>
          <RefreshCcw /> {sync.isPending ? "Checking…" : "Check payment status"}
        </Button>
      </div>
    </div>
  )
}

function FakeGateway({ session, onOutcome }: { session: PaymentSession; onOutcome: (status: PaymentStatus) => void }) {
  const simulate = useMutation({
    mutationFn: (approve: boolean) => checkoutApi.simulatePayment(session.orderId, approve),
    onSuccess: onOutcome,
    onError: (error) => toast.error(errorMessage(error))
  })

  return (
    <div className="space-y-4">
      <div className="rounded-md border-2 border-dashed border-warning/70 bg-warning/10 p-4 text-sm">
        <p className="flex items-center gap-2 font-semibold">
          <FlaskConical className="size-4 text-warning" /> Local test gateway
        </p>
        <p className="mt-1 text-muted-foreground">
          No card is charged. Decide how the bank answers — a decline keeps the order open so you can try again.
        </p>
      </div>
      <div className="grid grid-cols-2 gap-2">
        <Button variant="outline" size="lg" disabled={simulate.isPending} onClick={() => simulate.mutate(false)}>
          Decline
        </Button>
        <Button variant="volt" size="lg" disabled={simulate.isPending} onClick={() => simulate.mutate(true)}>
          <CreditCard /> Approve {formatMoney(session.amount, session.currency)}
        </Button>
      </div>
    </div>
  )
}

/**
 * The customer-driven payment step of an order. The amount comes from the server session;
 * card details never touch Evently (Stripe Payment Element runs in Stripe's iframe or PayOS hosted page).
 */
export function PaymentPanel({ orderId, className }: { orderId: string; className?: string }) {
  const queryClient = useQueryClient()
  const configurationQuery = useQuery(paymentConfigurationQuery)
  const [lastOutcome, setLastOutcome] = useState<PaymentStatus | null>(null)
  const returnedFromRedirect = useRef(new URLSearchParams(window.location.search).get("payment") === "returned")

  const sessionQuery = useQuery({
    queryKey: ["payment-session", orderId],
    queryFn: () => checkoutApi.startPayment(orderId),
    staleTime: Infinity,
    retry: false
  })

  const refreshOrder = () => {
    void queryClient.invalidateQueries({ queryKey: ["order", orderId] })
    void queryClient.invalidateQueries({ queryKey: ["orders"] })
  }

  const handleOutcome = (status: PaymentStatus) => {
    setLastOutcome(status)
    if (status.paymentStatus === "Succeeded") {
      toast.success("Payment confirmed", { description: "Issuing your tickets now." })
    } else if (status.gatewayStatus === "Declined") {
      toast.error("Payment declined", { description: status.failureReason ?? "Try another card." })
    }
    refreshOrder()
  }

  // Coming back from a 3-D Secure or PayOS redirect: ask the server what the gateway decided.
  useEffect(() => {
    if (!returnedFromRedirect.current) return
    returnedFromRedirect.current = false
    window.history.replaceState(null, "", window.location.pathname)
    void checkoutApi.syncPayment(orderId).then(handleOutcome, () => undefined)
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [orderId])

  const session = sessionQuery.data
  const configuration = configurationQuery.data
  const mode = session ? resolvePaymentPanelMode(session, configuration) : null
  const stripePromise = useMemo(
    () => (mode?.kind === "stripe" && mode.publishableKey ? stripeFor(mode.publishableKey, session?.stripeAccountId) : null),
    [mode?.kind, mode?.publishableKey, session?.stripeAccountId]
  )
  // Recomputed per session so a theme switch between orders is picked up.
  const appearance = useMemo(() => stripeAppearance(), [session?.clientSecret])

  const failure = lastOutcome?.failureReason ?? session?.failureReason ?? null
  const attempts = lastOutcome?.failedAttempts ?? session?.failedAttempts ?? 0

  return (
    <section className={cn("rounded-lg border-2 border-border-strong bg-card", className)} aria-labelledby="pay-heading">
      <header className="flex items-center justify-between border-b-2 border-border-strong p-5">
        <h2 id="pay-heading" className="font-display text-2xl font-extrabold tracking-tight uppercase">
          Pay
        </h2>
        <span className="flex items-center gap-1.5 font-mono text-[10px] font-semibold tracking-widest text-muted-foreground uppercase">
          <ShieldCheck className="size-3.5 text-success" />
          {mode?.kind === "stripe" ? "Secured by Stripe" : mode?.kind === "payos" ? "PayOS VietQR" : "Test mode"}
        </span>
      </header>

      <div className="space-y-4 p-5">
        {session?.directToSeller && (
          <p className="flex items-start gap-2 rounded-md border border-border-strong bg-muted/50 px-3 py-2 text-xs text-muted-foreground">
            <Building2 className="mt-0.5 size-3.5 shrink-0 text-foreground" />
            <span>
              Payment is processed directly by <strong className="text-foreground">{session.sellerLegalName ?? "the organizer"}</strong> via{" "}
              <span className="font-mono uppercase">{session.provider}</span>. Evently provides ticketing technology only.
            </span>
          </p>
        )}

        {attempts > 0 && failure && lastOutcome?.paymentStatus !== "Succeeded" && (
          <p className="rounded-md bg-destructive/10 px-3 py-2 text-sm">
            <span className="font-semibold">Attempt {attempts} declined:</span> {failure} Your seats are still held — try again.
          </p>
        )}

        {sessionQuery.isPending || configurationQuery.isPending ? (
          <div className="space-y-3">
            <Skeleton className="h-11" />
            <Skeleton className="h-11" />
            <Skeleton className="h-14" />
          </div>
        ) : sessionQuery.isError ? (
          <div className="space-y-3 text-sm">
            <p className="text-muted-foreground">{errorMessage(sessionQuery.error)}</p>
            <Button variant="outline" size="sm" onClick={() => void sessionQuery.refetch()}>
              <RefreshCcw /> Try again
            </Button>
          </div>
        ) : session && mode?.kind === "stripe" && stripePromise ? (
          <Elements stripe={stripePromise} options={{ clientSecret: session.clientSecret, appearance }}>
            <StripeForm session={session} onOutcome={handleOutcome} />
          </Elements>
        ) : session && mode?.kind === "payos" ? (
          <PayOsGateway session={session} onOutcome={handleOutcome} />
        ) : session ? (
          <FakeGateway session={session} onOutcome={handleOutcome} />
        ) : null}

        {mode?.kind === "stripe" && mode.testMode && (
          <p className="font-mono text-[11px] leading-relaxed text-muted-foreground">
            Test mode · 4242 4242 4242 4242 approves · 4000 0000 0000 0002 declines · any future date &amp; CVC
          </p>
        )}
      </div>
    </section>
  )
}
