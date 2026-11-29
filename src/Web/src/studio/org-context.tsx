import { createContext, useContext, useEffect, useMemo, useState } from "react"
import { useQuery } from "@tanstack/react-query"

import { organizationsApi } from "./api"
import type { MyOrganization, Organization, OrgCapability } from "./types"

const STORAGE_KEY = "evently-studio:organization"

interface OrgContextValue {
  /** Organizations I belong to (invitations to my verified email are accepted on load). */
  organizations: MyOrganization[]
  isLoading: boolean
  current: Organization | null
  currentId: string | null
  select: (organizationId: string) => void
  /** UI hint only — the server checks every request against the same role matrix. */
  can: (capability: OrgCapability) => boolean
  refresh: () => void
}

const OrgContext = createContext<OrgContextValue | null>(null)

function readStoredId(): string | null {
  try {
    return window.localStorage.getItem(STORAGE_KEY)
  } catch {
    return null
  }
}

export function OrgProvider({ children }: { children: React.ReactNode }) {
  const [selected, setSelected] = useState<string | null>(readStoredId)

  const mine = useQuery({ queryKey: ["organizations", "mine"], queryFn: ({ signal }) => organizationsApi.mine(signal), staleTime: 60_000 })
  const organizations = mine.data ?? []
  const currentId = organizations.find((o) => o.id === selected)?.id ?? organizations[0]?.id ?? null

  const current = useQuery({
    queryKey: ["organization", currentId],
    queryFn: ({ signal }) => organizationsApi.get(currentId!, signal),
    enabled: currentId !== null,
    staleTime: 30_000
  })

  useEffect(() => {
    if (!currentId) return
    try {
      window.localStorage.setItem(STORAGE_KEY, currentId)
    } catch {
      // Private mode: the choice just isn't remembered.
    }
  }, [currentId])

  const value = useMemo<OrgContextValue>(
    () => ({
      organizations,
      isLoading: mine.isPending || (currentId !== null && current.isPending),
      current: current.data ?? null,
      currentId,
      select: setSelected,
      can: (capability) => current.data?.myCapabilities.includes(capability) ?? false,
      refresh: () => {
        void mine.refetch()
        void current.refetch()
      }
    }),
    [organizations, mine, current, currentId]
  )

  return <OrgContext.Provider value={value}>{children}</OrgContext.Provider>
}

export function useOrg(): OrgContextValue {
  const value = useContext(OrgContext)
  if (!value) throw new Error("useOrg must be used inside <OrgProvider>")
  return value
}

/** The current organization, for pages that only render once one exists. */
export function useCurrentOrg(): Organization {
  const { current } = useOrg()
  if (!current) throw new Error("No organization selected")
  return current
}
