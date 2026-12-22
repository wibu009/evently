import { describe, expect, it } from "vitest"
import { resolvePaymentPanelMode } from "./payment-panel"

describe("resolvePaymentPanelMode", () => {
  it("routes PayOS sessions cleanly even if platform stripe config exists", () => {
    const mode = resolvePaymentPanelMode(
      { provider: "payos", publishableKey: null, testMode: false },
      { provider: "stripe", publishableKey: "pk_test_platform", testMode: true }
    )

    expect(mode).toEqual({
      kind: "payos",
      publishableKey: null,
      testMode: false
    })
  })

  it("uses session publishableKey for BYOPG Stripe Direct instead of platform key", () => {
    const mode = resolvePaymentPanelMode(
      { provider: "stripe", publishableKey: "pk_test_org_direct", testMode: true },
      { provider: "stripe", publishableKey: "pk_test_platform", testMode: true }
    )

    expect(mode).toEqual({
      kind: "stripe",
      publishableKey: "pk_test_org_direct",
      testMode: true
    })
  })

  it("falls back to fake simulation mode when provider is fake", () => {
    const mode = resolvePaymentPanelMode(
      { provider: "fake", publishableKey: null, testMode: true },
      undefined
    )

    expect(mode).toEqual({
      kind: "fake",
      publishableKey: null,
      testMode: true
    })
  })
})
