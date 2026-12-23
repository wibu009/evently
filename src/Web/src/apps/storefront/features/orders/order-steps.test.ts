import { beforeEach, describe, expect, it } from "vitest"

import { setActiveLocale, translate } from "@/shared/i18n"
import { stepsFor } from "./order-steps"
import type { OrderResponse } from "./types"

const order = (status: string, fulfillmentState?: string) => ({ status, fulfillmentState }) as OrderResponse
const last = (o: OrderResponse, issued: number, valid: number) => stepsFor(o, { issued, valid }, translate).at(-1)?.detail

describe("stepsFor", () => {
  beforeEach(() => setActiveLocale("en"))

  it("counts only the tickets that still open the door", () => {
    expect(last(order("Paid", "Fulfilled"), 3, 2)).toBe("2 ready to scan")
  })

  it("says so when every ticket was voided, instead of \"0 ready to scan\"", () => {
    expect(last(order("Paid", "Fulfilled"), 2, 0)).toBe("No longer valid")
  })

  it("speaks the language of the visitor", () => {
    setActiveLocale("vi")
    expect(stepsFor(order("Pending"), { issued: 0, valid: 0 }, translate).map((s) => s.label)).toEqual(["Đã giữ chỗ", "Thanh toán", "Vé"])
    setActiveLocale("en")
  })
})
