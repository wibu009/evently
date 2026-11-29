import { getValidAccessToken, handleUnauthorizedResponse, isStepUpChallenge, requestStepUpAuthentication } from "@/features/auth"
import { config } from "@/shared/lib/config"
export class ApiError extends Error {
  readonly status: number
  readonly title: string
  readonly detail: string
  readonly errors: Record<string, string[]>

  constructor(status: number, title: string, detail: string, errors?: Record<string, string[]>) {
    super(detail || title)
    this.name = "ApiError"
    this.status = status
    this.title = title
    this.detail = detail
    this.errors = errors ?? {}
  }
}

interface ProblemDetails {
  title?: string
  detail?: string
  status?: number
  errors?: Record<string, string[]>
}

interface RequestOptions {
  method?: "GET" | "POST" | "PUT" | "DELETE"
  body?: unknown
  signal?: AbortSignal
}

async function request<TResponse>(baseUrl: string, path: string, options: RequestOptions = {}): Promise<TResponse> {
  const accessToken = await getValidAccessToken()

  const headers: Record<string, string> = {
    Accept: "application/json"
  }

  if (options.body !== undefined) {
    headers["Content-Type"] = "application/json"
  }

  if (accessToken) {
    headers["Authorization"] = `Bearer ${accessToken}`
  }

  let response: Response

  try {
    response = await fetch(`${baseUrl}${path}`, {
      method: options.method ?? "GET",
      headers,
      body: options.body === undefined ? undefined : JSON.stringify(options.body),
      signal: options.signal
    })
  } catch (error) {
    if (error instanceof DOMException && error.name === "AbortError") {
      throw error
    }

    throw new ApiError(0, "Network error", "We can't reach Evently right now. Check your connection and try again.")
  }

  if (response.status === 401 && isStepUpChallenge(response)) {
    // RFC 10005: the endpoint demands a stronger authentication level
    // (e.g. refunds). Redirect into the IdP step-up flow.
    await requestStepUpAuthentication()

    throw new ApiError(
      401,
      "Step-up authentication",
      "This action needs a second factor. Confirm it with your authenticator or passkey, then try again."
    )
  }

  if (response.status === 401) {
    handleUnauthorizedResponse(accessToken !== null)

    throw new ApiError(401, "Unauthorized", accessToken ? "Your session expired. Sign in again to continue." : "Sign in to continue.")
  }

  if (response.status === 403) {
    throw new ApiError(403, "Forbidden", "Your account doesn't have access to this action.")
  }

  if (response.status === 204) {
    return undefined as TResponse
  }

  if (!response.ok) {
    let problem: ProblemDetails = {}
    try {
      problem = (await response.json()) as ProblemDetails
    } catch {
      // Non-JSON error body (e.g. raw gateway errors)
    }

    throw new ApiError(
      response.status,
      problem.title ?? response.statusText,
      problem.detail ?? problem.title ?? response.statusText,
      problem.errors
    )
  }

  const text = await response.text()

  return (text.length > 0 ? JSON.parse(text) : undefined) as TResponse
}

/** Human-readable message for any error thrown by a query or mutation. */
export function errorMessage(error: unknown, fallback = "Something went wrong. Please try again."): string {
  if (error instanceof ApiError) {
    return error.detail || error.title || fallback
  }

  if (error instanceof Error && error.message) {
    return error.message
  }

  return fallback
}

/**
 * Downloads an authenticated file (CSV exports) and hands it to the browser as a save. Plain links can't carry the
 * bearer token, so the file is fetched and saved from a temporary object URL.
 */
async function download(baseUrl: string, path: string, fallbackName: string): Promise<void> {
  const accessToken = await getValidAccessToken()
  const response = await fetch(`${baseUrl}${path}`, { headers: accessToken ? { Authorization: `Bearer ${accessToken}` } : {} })
  if (!response.ok) {
    throw new ApiError(response.status, response.statusText, response.status === 403 ? "Your account doesn't have access to this export." : "The export could not be created.")
  }

  const disposition = response.headers.get("content-disposition") ?? ""
  const name = /filename\*?=(?:UTF-8'')?"?([^";]+)"?/i.exec(disposition)?.[1] ?? fallbackName
  const url = URL.createObjectURL(await response.blob())
  try {
    const link = document.createElement("a")
    link.href = url
    link.download = decodeURIComponent(name)
    document.body.appendChild(link)
    link.click()
    link.remove()
  } finally {
    URL.revokeObjectURL(url)
  }
}

export const api = {
  download: (path: string, fallbackName: string) => download(config.apiBaseUrl, path, fallbackName),
  /** Core API host (Events, Users, Attendance modules). */
  get: <T>(path: string, signal?: AbortSignal) => request<T>(config.apiBaseUrl, path, { method: "GET", signal }),
  post: <T>(path: string, body?: unknown) => request<T>(config.apiBaseUrl, path, { method: "POST", body }),
  put: <T>(path: string, body?: unknown) => request<T>(config.apiBaseUrl, path, { method: "PUT", body }),
  delete: <T>(path: string) => request<T>(config.apiBaseUrl, path, { method: "DELETE" }),

  /** Ticketing API host (Carts, Orders, Payments, Tickets, Waiting List, Promo Codes). */
  ticketing: {
    get: <T>(path: string, signal?: AbortSignal) =>
      request<T>(config.ticketingBaseUrl, path, { method: "GET", signal }),
    post: <T>(path: string, body?: unknown) => request<T>(config.ticketingBaseUrl, path, { method: "POST", body }),
    put: <T>(path: string, body?: unknown) => request<T>(config.ticketingBaseUrl, path, { method: "PUT", body }),
    delete: <T>(path: string) => request<T>(config.ticketingBaseUrl, path, { method: "DELETE" }),
    download: (path: string, fallbackName: string) => download(config.ticketingBaseUrl, path, fallbackName)
  }
}
