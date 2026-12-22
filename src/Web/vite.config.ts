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
  storefront: { root: path.resolve(__dirname, "src/apps/storefront"), port: 5173 },
  studio: { root: path.resolve(__dirname, "src/apps/studio"), port: 5174 },
  console: { root: path.resolve(__dirname, "src/apps/console"), port: 5175 }
} as const

type AppName = keyof typeof apps

export default defineConfig(({ mode }) => {
  const name: AppName = mode === "studio" || mode === "console" ? mode : "storefront"
  const app = apps[name]

  return {
    root: app.root,
    envDir: __dirname,
    publicDir: path.resolve(__dirname, "public"),
    plugins: [react(), tailwindcss()],
    resolve: {
      alias: {
        "@": path.resolve(__dirname, "./src")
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
      outDir: path.resolve(__dirname, "dist", name),
      emptyOutDir: true,
      rollupOptions: {
        output: {
          manualChunks: {
            react: ["react", "react-dom", "react-router"],
            auth: ["oidc-client-ts"],
            data: ["@tanstack/react-query"],
            ui: ["lucide-react", "sonner"]
          }
        }
      }
    }
  }
})
