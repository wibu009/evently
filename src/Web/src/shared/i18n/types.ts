import type { Locale } from "date-fns"

export interface LocaleMeta<TCode extends string = string> {
  /** BCP-47 short tag stored in localStorage & sent to OIDC `ui_locales` (e.g. "en", "vi"). */
  code: TCode
  /** Native display name shown in the language switcher (never translated). */
  nativeLabel: string
  /** Short 2–3 letter badge shown inside compact triggers. */
  shortLabel: string
  /** Locale tag passed to `Intl.NumberFormat` / `Intl.DateTimeFormat`. */
  intlLocale: string
  /** `date-fns` locale object matching `code`. */
  dateFnsLocale: Locale
  /** Text direction applied to `<html dir="...">`. */
  dir: "ltr" | "rtl"
}

export type DeepStringRecord<T> = {
  [K in keyof T]: T[K] extends string ? string : DeepStringRecord<T[K]>
}

export type TranslateParams = Record<string, string | number>

type DotPaths<T, Prefix extends string = ""> = {
  [K in keyof T & string]: T[K] extends string
    ? `${Prefix}${K}`
    : DotPaths<T[K], `${Prefix}${K}.`>
}[keyof T & string]

export type TranslationKeyOf<TDict> = DotPaths<TDict>
