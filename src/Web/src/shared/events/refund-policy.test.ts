import { describe, expect, it } from "vitest"

import { allowedPolicies, refundPromise } from "./refund-policy"

const start = "2030-06-30T20:00:00Z"

describe("refund policy", () => {
  it("names the last moment of an automatic refund", () => {
    expect(refundPromise("SevenDays", start, Date.parse("2030-06-01T00:00:00Z"))).toEqual({ key: "refunds.promise.until", untilUtc: "2030-06-23T20:00:00.000Z" })
  })

  it("does not promise a refund whose deadline has passed, or a policy it does not know", () => {
    expect(refundPromise("SevenDays", start, Date.parse("2030-06-24T00:00:00Z")).key).toBe("refunds.promise.onRequest")
    expect(refundPromise("Whatever", start).key).toBe("refunds.promise.onRequest")
    expect(refundPromise("None", start).key).toBe("refunds.promise.none")
  })

  it("only lets a published event become more generous", () => {
    expect(allowedPolicies("SevenDays", true)).toEqual(["SevenDays", "OneDay"])
    expect(allowedPolicies("SevenDays", false)).toHaveLength(5)
  })
})
