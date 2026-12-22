import { createContext, useCallback, useContext, useEffect, useMemo, useState } from "react"

import {
  DEFAULT_LOCALE,
  getLocaleMeta,
  isSupportedLocale,
  MESSAGES,
  SUPPORTED_LOCALES,
  type LocaleCode
} from "./locales"
import type { LocaleMeta, TranslateParams, TranslationKeyOf } from "./types"
import type { en } from "./locales/en"

export type TranslationKey = TranslationKeyOf<typeof en>
export { SUPPORTED_LOCALES, DEFAULT_LOCALE, isSupportedLocale, getLocaleMeta }
export type { LocaleCode, LocaleMeta, TranslateParams }

const STORAGE_KEY = "evently-locale"

let activeLocale: LocaleCode = resolveInitialLocale()

function normalizeTag(tag: string | null | undefined): LocaleCode | null {
  if (!tag) return null
  const lower = tag.trim().toLowerCase()
  if (isSupportedLocale(lower)) return lower
  const base = lower.split(/[-_]/)[0]
  return isSupportedLocale(base) ? base : null
}

/** Picks persisted user preference first, then matching `navigator.languages`, else `en`. */
export function resolveInitialLocale(): LocaleCode {
  try {
    const stored = typeof localStorage !== "undefined" ? localStorage.getItem(STORAGE_KEY) : null
    const matchedStored = normalizeTag(stored)
    if (matchedStored) return matchedStored
  } catch {
    // Ignore private-browsing storage errors.
  }

  if (typeof navigator !== "undefined") {
    const candidates = navigator.languages?.length ? navigator.languages : [navigator.language]
    for (const candidate of candidates) {
      const matched = normalizeTag(candidate)
      if (matched) return matched
    }
  }

  return DEFAULT_LOCALE
}

function lookupPath(dict: unknown, key: string): string | null {
  let node: unknown = dict
  for (const segment of key.split(".")) {
    if (node && typeof node === "object" && segment in node) {
      node = (node as Record<string, unknown>)[segment]
    } else {
      return null
    }
  }
  return typeof node === "string" ? node : null
}

function interpolate(template: string, params?: TranslateParams): string {
  if (!params) return template
  return template.replace(/\{\{(\w+)\}\}/g, (_, name: string) =>
    name in params ? String(params[name]) : `{{${name}}}`
  )
}

export function getActiveLocale(): LocaleCode {
  return activeLocale
}

export function getActiveLocaleMeta(): LocaleMeta<LocaleCode> {
  return getLocaleMeta(activeLocale)
}

export function setActiveLocale(next: LocaleCode): void {
  activeLocale = next
  const meta = getLocaleMeta(next)
  if (typeof document !== "undefined") {
    document.documentElement.lang = meta.code
    document.documentElement.dir = meta.dir
  }
  try {
    if (typeof localStorage !== "undefined") {
      localStorage.setItem(STORAGE_KEY, next)
    }
  } catch {
    // Ignore storage errors.
  }
}

export function translate(key: TranslationKey, params?: TranslateParams, localeOverride?: LocaleCode): string {
  const code = localeOverride ?? activeLocale
  const primary = lookupPath(MESSAGES[code], key)
  const resolved = primary ?? lookupPath(MESSAGES[DEFAULT_LOCALE], key) ?? key
  return interpolate(resolved, params)
}

interface I18nContextValue {
  locale: LocaleCode
  meta: LocaleMeta<LocaleCode>
  locales: readonly LocaleMeta<LocaleCode>[]
  setLocale: (locale: LocaleCode) => void
  t: (key: TranslationKey, params?: TranslateParams) => string
}

const I18nContext = createContext<I18nContextValue>({
  locale: DEFAULT_LOCALE,
  meta: getLocaleMeta(DEFAULT_LOCALE),
  locales: SUPPORTED_LOCALES,
  setLocale: setActiveLocale,
  t: (key, params) => translate(key, params, DEFAULT_LOCALE)
})

export function I18nProvider({ children, defaultLocale }: { children: React.ReactNode; defaultLocale?: LocaleCode }) {
  const [locale, setLocaleState] = useState<LocaleCode>(() => {
    const initial = defaultLocale ?? resolveInitialLocale()
    setActiveLocale(initial)
    return initial
  })

  useEffect(() => {
    setActiveLocale(locale)
  }, [locale])

  const setLocale = useCallback((next: LocaleCode) => {
    setActiveLocale(next)
    setLocaleState(next)
  }, [])

  const t = useCallback((key: TranslationKey, params?: TranslateParams) => translate(key, params, locale), [locale])

  const value = useMemo<I18nContextValue>(
    () => ({
      locale,
      meta: getLocaleMeta(locale),
      locales: SUPPORTED_LOCALES,
      setLocale,
      t
    }),
    [locale, setLocale, t]
  )

  return <I18nContext.Provider value={value}>{children}</I18nContext.Provider>
}

// eslint-disable-next-line react-refresh/only-export-components
export function useI18n(): I18nContextValue {
  return useContext(I18nContext)
}
