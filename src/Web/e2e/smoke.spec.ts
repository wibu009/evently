import { expect, test } from "@playwright/test"

const studioUrl = process.env.E2E_STUDIO_URL ?? "http://localhost:3001"
const consoleUrl = process.env.E2E_CONSOLE_URL ?? "http://localhost:3002"

test("discover shows curated rails and infinite browse", async ({ page }) => {
  await page.goto("/events")
  await expect(page.getByRole("heading", { name: /what’s on/i })).toBeVisible()
  await expect(page.getByRole("region", { name: "All events" })).toBeVisible()
  await expect(page.locator("a[href^='/events/']").first()).toBeVisible()
})

test("an event page shows tiers with live stock and the venue", async ({ page }) => {
  await page.goto("/events")
  await page.locator("a[href^='/events/']").first().click()
  await expect(page.getByRole("heading", { name: "Tickets" })).toBeVisible()
  await expect(page.getByRole("link", { name: /google maps/i })).toBeVisible()
  await expect(page.getByRole("button", { name: /add|notify me/i }).first()).toBeVisible()
})

test("public pages never scroll sideways", async ({ page }) => {
  // Regression: grid items kept their min-content width and one card pushed /events to 438px on a 375px phone.
  for (const path of ["/", "/events", "/o/evently-demo"]) {
    await page.goto(path)
    await page.waitForLoadState("networkidle")
    const { scroll, client } = await page.evaluate(() => ({ scroll: document.documentElement.scrollWidth, client: document.documentElement.clientWidth }))
    expect(scroll, `${path} is wider than the viewport`).toBeLessThanOrEqual(client + 1)
  }

  await page.goto("/events")
  await page.locator("a[href^='/events/']").first().click()
  await expect(page.getByRole("heading", { name: "Tickets" })).toBeVisible()
  const event = await page.evaluate(() => document.documentElement.scrollWidth - document.documentElement.clientWidth)
  expect(event).toBeLessThanOrEqual(1)
})

test("Studio sends organizers to the Studio sign-in (second factor, organizer copy)", async ({ page }) => {
  await page.goto(studioUrl)
  await expect(page).toHaveURL(/\/realms\/evently\/protocol\/openid-connect\/auth\?.*client_id=evently-studio/)
  await expect(page.getByText(/run your own show/i)).toBeVisible()
})

test("Console sign-in is labelled staff-only", async ({ page }) => {
  await page.goto(consoleUrl)
  // Staff have a realm of their own: a marketplace account cannot even be typed in here successfully.
  await expect(page).toHaveURL(/\/realms\/evently-staff\/protocol\/openid-connect\/auth\?.*client_id=evently-console/)
  await expect(page.getByText(/staff entrance/i)).toBeVisible()
})
