import path from "node:path"

import tailwindcss from "@tailwindcss/vite"
import react from "@vitejs/plugin-react"
import { defineConfig } from "vite"

/**
 * Three separate apps, three OIDC clients, three bundles — nothing of Studio or Console ever
 * ships inside the storefront:
 *
 *   vite                      storefront  :5173  (evently-public-client)
 *   vite --mode studio        studio      :5174  (evently-studio, always MFA)
 *   vite --mode console       console     :5175  (evently-console, staff only, always MFA)
 *
 * `--mode` also loads `.env.<mode>`, which sets the client id and `VITE_OIDC_ACR_VALUES`.
 */
const apps = {
  storefront: { root: path.resolve(import.meta.dirname, "src/apps/storefront"), port: 5173 },
  studio: { root: path.resolve(import.meta.dirname, "src/apps/studio"), port: 5174 },
  console: { root: path.resolve(import.meta.dirname, "src/apps/console"), port: 5175 }
} as const

type AppName = keyof typeof apps

/** Matches the files of the given npm packages, on Windows and POSIX paths. */
const vendor = (...packages: string[]) =>
  new RegExp(`[\\\\/]node_modules[\\\\/](?:${packages.map((name) => name.replace("/", "[\\\\/]")).join("|")})[\\\\/]`)

export default defineConfig(({ mode }) => {
  const name: AppName = mode === "studio" || mode === "console" ? mode : "storefront"
  const app = apps[name]

  return {
    root: app.root,
    envDir: import.meta.dirname,
    publicDir: path.resolve(import.meta.dirname, "public"),
    plugins: [react(), tailwindcss()],
    resolve: {
      alias: {
        "@": path.resolve(import.meta.dirname, "./src")
      }
    },
    server: {
      port: app.port,
      strictPort: true
    },
    preview: {
      port: app.port,
      strictPort: true
    },
    build: {
      outDir: path.resolve(import.meta.dirname, "dist", name),
      emptyOutDir: true,
      rolldownOptions: {
        output: {
          codeSplitting: {
            groups: [
              { name: "react", test: vendor("react", "react-dom", "scheduler", "react-router") },
              { name: "auth", test: vendor("oidc-client-ts") },
              { name: "data", test: vendor("@tanstack/react-query", "@tanstack/query-core") },
              { name: "ui", test: vendor("lucide-react", "sonner") }
            ]
          }
        }
      }
    }
  }
})
