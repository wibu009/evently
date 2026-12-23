import { afterEach, describe, expect, it } from "vitest"

import { setActiveLocale, translate } from "@/shared/i18n"
import { describeAction, isStaffAction } from "./audit-text"

describe("activity log texts", () => {
  afterEach(() => setActiveLocale("en"))

  it("says what happened in the chosen language", () => {
    expect(describeAction("PublishEvent", translate)).toBe("Published an event")
    setActiveLocale("vi")
    expect(describeAction("PublishEvent", translate)).toBe("Đăng sự kiện")
  })

  it("credits Evently's staff, not an outsider, with what was done in the Console", () => {
    expect(isStaffAction("Console.TakedownEvent")).toBe(true)
    expect(isStaffAction("Platform.SuspendOrganization")).toBe(true)
    expect(isStaffAction("CancelEvent")).toBe(false)
    expect(describeAction("Console.TakedownEvent", translate)).toBe("Evently staff: Took an event down")
  })

  it("still names an action that has no text yet", () => {
    expect(describeAction("MergeOrders", translate)).toBe("Merge Orders")
  })
})
