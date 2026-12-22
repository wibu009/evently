import { enUS, vi as viDateLocale } from "date-fns/locale"

import type { LocaleMeta } from "../types"
import { en } from "./en"
import { vi } from "./vi"

/**
 * Single registry for all supported UI languages in Evently Web.
 *
 * Adding a new language (e.g. `ja`, `ko`, `fr`):
 *  1. Create `locales/<code >.ts` satisfying `DeepStringRecord<typeof en>` (copy `vi.ts`).
 *  2. Add an entry to `SUPPORTED_LOCALES` and `MESSAGES` below (and optionally a `date-fns/locale`).
 */
export const DEFAULT_LOCALE = "en" as const

export const SUPPORTED_LOCALES = [
  {
    code: "en",
    nativeLabel: "English",
    shortLabel: "EN",
    intlLocale: "en-US",
    dateFnsLocale: enUS,
    dir: "ltr"
  },
  {
    code: "vi",
    nativeLabel: "Tiếng Việt",
    shortLabel: "VI",
    intlLocale: "vi-VN",
    dateFnsLocale: viDateLocale,
    dir: "ltr"
  }
] as const

export type LocaleCode = (typeof SUPPORTED_LOCALES)[number]["code"]

export const MESSAGES: Record<LocaleCode, typeof en | typeof vi> = {
  en,
  vi
}

export function isSupportedLocale(value: string | null | undefined): value is LocaleCode {
  if (!value) return false
  return SUPPORTED_LOCALES.some((item) => item.code === value)
}

export function getLocaleMeta(code: LocaleCode): LocaleMeta<LocaleCode> {
  return SUPPORTED_LOCALES.find((item) => item.code === code) ?? SUPPORTED_LOCALES[0]
}
