import { api } from "@/shared/lib/http"
import type { UserProfile } from "./types"

export const usersApi = {
  myProfile: (signal?: AbortSignal) => api.get<UserProfile>("/users/my-profile", signal),
  myPermissions: (signal?: AbortSignal) => api.get<PermissionsResponse>("/users/my-permissions", signal),
  /** The user is taken from the access token server-side. */
  updateMyProfile: (body: { firstName: string; lastName: string }) => api.put<void>("/users/my-profile", body),
  /** Emergency lock: signs out everywhere, voids the password and emails a link for a new one. */
  secureMyAccount: () => api.post<{ emailSent: boolean }>("/users/my-profile/secure", {})
}

export interface PermissionsResponse {
  userId: string
  permissions: string[]
}
