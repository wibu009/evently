import { defineConfig, devices } from "@playwright/test"

/**
 * Smoke tests against a running stack (docker compose up, or Aspire):
 *   E2E_STOREFRONT_URL (default http://localhost:3000), E2E_STUDIO_URL (3001), E2E_CONSOLE_URL (3002).
 */
export default defineConfig({
  testDir: "./e2e",
  timeout: 45_000,
  retries: 0,
  reporter: [["list"]],
  use: {
    baseURL: process.env.E2E_STOREFRONT_URL ?? "http://localhost:3000",
    trace: "retain-on-failure",
    // E2E_CHANNEL=chrome runs the installed Google Chrome instead of Playwright's own Chromium.
    ...(process.env.E2E_CHANNEL ? { channel: process.env.E2E_CHANNEL } : {})
  },
  projects: [
    { name: "desktop", use: { ...devices["Desktop Chrome"], ...(process.env.E2E_CHANNEL ? { channel: process.env.E2E_CHANNEL } : {}) } },
    { name: "mobile", use: { ...devices["Pixel 7"], ...(process.env.E2E_CHANNEL ? { channel: process.env.E2E_CHANNEL } : {}) } }
  ]
})
