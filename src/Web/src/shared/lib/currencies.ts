import { getActiveLocaleMeta } from "@/shared/i18n"

/** Mirrors `Evently.Common.Domain/Money/Currencies.cs` (a test compares them); the server decides. */
export const CURRENCIES = [
  { code: "USD", decimals: 2, lowestPrice: 0.5 },
  { code: "EUR", decimals: 2, lowestPrice: 0.5 },
  { code: "GBP", decimals: 2, lowestPrice: 0.5 },
  { code: "CHF", decimals: 2, lowestPrice: 0.5 },
  { code: "SEK", decimals: 2, lowestPrice: 5 },
  { code: "NOK", decimals: 2, lowestPrice: 5 },
  { code: "DKK", decimals: 2, lowestPrice: 4 },
  { code: "CAD", decimals: 2, lowestPrice: 0.5 },
  { code: "AUD", decimals: 2, lowestPrice: 0.5 },
  { code: "NZD", decimals: 2, lowestPrice: 0.5 },
  { code: "SGD", decimals: 2, lowestPrice: 0.5 },
  { code: "HKD", decimals: 2, lowestPrice: 4 },
  { code: "JPY", decimals: 0, lowestPrice: 50 },
  { code: "KRW", decimals: 0, lowestPrice: 500 },
  { code: "VND", decimals: 0, lowestPrice: 10000 },
  { code: "THB", decimals: 2, lowestPrice: 15 },
  { code: "MYR", decimals: 2, lowestPrice: 2 },
  { code: "PHP", decimals: 2, lowestPrice: 25 },
  { code: "IDR", decimals: 2, lowestPrice: 8000 },
  { code: "INR", decimals: 2, lowestPrice: 40 }
] as const

function find(code: string) {
  return CURRENCIES.find((c) => c.code === code.toUpperCase())
}

/** The `step` (and smallest amount) of a number input for this currency: whole dong and yen, cents elsewhere. */
export function currencyStep(code: string): string {
  return find(code)?.decimals === 0 ? "1" : "0.01"
}

/** What giving these tickets back really pays: never more than what is left of the order, like on the server. */
export function refundTotal(amounts: number[], refundable: number): { amount: number; reduced: boolean } {
  const sum = amounts.reduce((total, amount) => total + amount, 0)
  return { amount: Math.min(sum, refundable), reduced: sum - refundable > 0.005 }
}

/** A price tickets can go on sale at: free, or at least the lowest amount gateways charge. */
export function isSellablePrice(price: number, code: string): boolean {
  return price === 0 || price >= (find(code)?.lowestPrice ?? 0)
}

export function lowestPrice(code: string): number {
  return find(code)?.lowestPrice ?? 0
}

/** "VND · Vietnamese Dong", named in the user's language. */
export function currencyLabel(code: string): string {
  try {
    const name = new Intl.DisplayNames([getActiveLocaleMeta().intlLocale], { type: "currency" }).of(code)
    return name && name !== code ? `${code} · ${name}` : code
  } catch {
    return code
  }
}
