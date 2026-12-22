/**
 * Accepts only absolute http(s) URLs with no embedded credentials, whitespace, or control chars.
 * Blocks `javascript:`, `data:`, `vbscript:`, `file:`, and malformed strings before reaching `href`/`src`.
 */
export function safeHttpUrl(raw: string | null | undefined): string | null {
  if (!raw) return null
  const trimmed = raw.trim()
  if (trimmed.length === 0 || trimmed.length > 500) return null
  if (/[\u0000-\u001f\u007f\s<>"'`]/.test(trimmed)) return null

  try {
    const parsed = new URL(trimmed)
    if (parsed.protocol !== "https:" && parsed.protocol !== "http:") return null
    if (parsed.username || parsed.password) return null
    if (!parsed.hostname) return null
    return parsed.toString()
  } catch {
    return null
  }
}
