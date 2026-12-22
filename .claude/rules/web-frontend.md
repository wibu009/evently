---
paths:
  - "src/Web/**"
  - "infra/keycloak/theme/**"
---

# Web frontend rules

- **Internationalization:** every visible string, `aria-label`, `title`, placeholder, toast and error goes through
  `useI18n().t(...)` with keys in both `src/Web/src/shared/i18n/locales/en.ts` and `vi.ts` (TypeScript fails on a missing
  key). No hardcoded UI text. API error messages are English today: map error codes to translated text instead of showing
  `detail` when a code is available. Keycloak theme text lives in `infra/keycloak/theme/src/login/locales`.
- **Security:** no `dangerouslySetInnerHTML`/`innerHTML`/`eval`; user URLs only through `shared/lib/safe-url`; user colours
  only through the hex validators; external links `rel="noopener noreferrer"`; tokens only in the oidc `sessionStorage`
  store; no secret or key in `VITE_*` variables (everything there ships to the browser). The UI is never the authorization
  layer: hiding a button is not access control.
- **CSP:** the apps run under a Content-Security-Policy without inline scripts (`src/Web/nginx/security-headers.inc.template`,
  `connect-src` generated in `src/Web/Dockerfile`). Put scripts in files (see `public/theme-init.js`), never inline; a new
  external origin (API, iframe, image host) is added to the policy on purpose. After a change that loads something new, open
  the page in the browser and check the console for CSP violations.
- **Auth flows:** keep Authorization Code + PKCE (S256); never enable implicit or password grants in the apps; the language
  is passed to Keycloak as `ui_locales`.
- **Quality:** TypeScript strict, no `any`/`@ts-ignore` without a reason, accessible names and keyboard use, light and dark
  themes both checked, Vietnamese text checked for overflow. Run `npm run typecheck` and `npm test`; add a vitest test for
  behavior and, for a user journey, a Playwright check.
- **Dependencies:** follow the supply-chain rules in `security.md`; run `npm audit --omit=dev` before a PR that changes them.
- **Verification:** change UI, then look at it in the browser against the local stack with the AI agent accounts
  (`local-dev-env`); a passing typecheck alone does not prove a page works.
