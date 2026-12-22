# Evently Localization (i18n) Guide

## Web Apps (Storefront, Studio, Console — `src/Web`)

1. Create `src/Web/src/shared/i18n/locales/<code>.ts` copying `vi.ts` and typing it as `DeepStringRecord<typeof en>` (TypeScript will fail the build if any key is missing or mistyped).
2. Register the locale metadata (`code`, `nativeLabel`, `shortLabel`, `intlLocale`, `dateFnsLocale`, `dir`) and dictionary inside `src/Web/src/shared/i18n/locales/index.ts`.
3. Run `npm run test` — `src/shared/i18n/i18n.test.tsx` automatically verifies key parity across all registered locales.

## Keycloak Login Theme (`infra/keycloak/theme`)

1. If the language is not built into `@keycloakify/login-ui`'s default set, create `infra/keycloak/theme/src/login/locales/kc-<code>.ts` exporting a pure object literal (`const messages = { ... }; export default messages as Record<MessageKey, string>;`) and register it inline inside `.withExtraLanguages({ ... })` in `infra/keycloak/theme/src/login/i18n.ts` (Keycloakify's build-time AST analyzer requires inline pure object literals).
2. Add the matching `<code>` translation object inline inside `.withCustomTranslations({ ... })` in `infra/keycloak/theme/src/login/i18n.ts`, and add `<code>` to `infra/keycloak/realm/evently-realm-export.json` (`supportedLocales`).
3. Rebuild the JAR (`npm run build-keycloak-theme` in `infra/keycloak/theme`) and copy `dist_keycloak/keycloak-theme-for-kc-all-other-versions.jar` to `infra/keycloak/providers/evently-keycloak-theme.jar`.
