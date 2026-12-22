import { describe, expect, it, vi } from "vitest"

vi.mock("oidc-client-ts", () => ({
  UserManager: class {
    getUser = vi.fn().mockResolvedValue(null)
    removeUser = vi.fn()
    signinSilent = vi.fn()
  },
  WebStorageStateStore: class {}
}))

const { getValidAccessToken, isStepUpChallenge, sanitizeReturnPath, stepUpMaxAge, tokenAgeSeconds, tokenLevel } = await import("./session")

const tokenWith = (payload: object) =>
  `h.${btoa(JSON.stringify(payload)).replace(/\+/g, "-").replace(/\//g, "_").replace(/=+$/, "")}.s`

describe("tokenLevel", () => {
  it("reads the LoA so a token that already has it never triggers another sign-in", () => {
    expect(tokenLevel(tokenWith({ acr: "2", azp: "evently-console" }))).toBe(2)
    expect(tokenLevel(tokenWith({ acr: "1" }))).toBe(1)
    expect(tokenLevel(tokenWith({}))).toBe(0)
    expect(tokenLevel("not-a-jwt")).toBe(0)
    expect(tokenLevel(undefined)).toBe(0)
  })
})

describe("recent sign-in (RFC 9470 max_age)", () => {
  it("reads how long ago the person signed in from auth_time", () => {
    const now = Date.UTC(2026, 11, 2, 12, 0, 0)
    const authTime = now / 1000 - 600

    expect(tokenAgeSeconds(tokenWith({ auth_time: authTime }), now)).toBe(600)
    expect(tokenAgeSeconds(tokenWith({ auth_time: authTime + 3600 }), now)).toBe(0)
  })

  it("treats a token without a readable auth_time as unknown, so a fresh sign-in is requested", () => {
    expect(tokenAgeSeconds(tokenWith({}))).toBeNull()
    expect(tokenAgeSeconds(tokenWith({ auth_time: "soon" }))).toBeNull()
    expect(tokenAgeSeconds("not-a-jwt")).toBeNull()
    expect(tokenAgeSeconds(undefined)).toBeNull()
  })

  it("takes max_age from the challenge, only when the API asks for it", () => {
    const withAge = new Response(null, { status: 401, headers: { "WWW-Authenticate": 'Bearer error="insufficient_user_authentication", acr_values="2", max_age="900"' } })
    const withoutAge = new Response(null, { status: 401, headers: { "WWW-Authenticate": 'Bearer error="insufficient_user_authentication", acr_values="2"' } })

    expect(stepUpMaxAge(withAge)).toBe(900)
    expect(stepUpMaxAge(withoutAge)).toBeNull()
  })
})

describe("sanitizeReturnPath", () => {
  it.each([
    ["/events/1", "/events/1"],
    ["/tickets?x=1", "/tickets?x=1"],
    ["//evil.example/phish", "/"],
    ["https://evil.example", "/"],
    ["/auth/callback?code=x", "/"],
    [undefined, "/"]
  ])("%s → %s (no open redirects after sign-in)", (input, expected) => {
    expect(sanitizeReturnPath(input)).toBe(expected)
  })
})

describe("step-up challenge detection", () => {
  it("recognises RFC 9470 insufficient_user_authentication only", () => {
    const challenge = new Response(null, { status: 401, headers: { "WWW-Authenticate": 'Bearer error="insufficient_user_authentication", acr_values="2"' } })
    const plain = new Response(null, { status: 401, headers: { "WWW-Authenticate": 'Bearer error="invalid_token"' } })

    expect(isStepUpChallenge(challenge)).toBe(true)
    expect(isStepUpChallenge(plain)).toBe(false)
  })
})

describe("anonymous visitors", () => {
  it("get no token and trigger no session side effects", async () => {
    await expect(getValidAccessToken()).resolves.toBeNull()
  })
})
