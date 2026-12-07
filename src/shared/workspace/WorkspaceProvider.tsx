import { useMemo, useState, type ReactNode } from 'react'
import { useQuery } from '@tanstack/react-query'
import { getFilterContext, getMe, getWorkspace } from '../api/endpoints'
import { queryKeys, type KeyOwner } from '../api/queryKeys'
import type { Envelope, FilterContextData, UserContext, WorkspaceData } from '../api/types'
import { defaultSelection, reconcile, withDefaults, type ContextSelection } from '../context/contextModel'
import { WorkspaceContext, type WorkspaceValue } from './useWorkspace'

/**
 * Loads who the user is (`/me`), their workspace for the active persona (`/workspace`) and the choices the context bar offers (`/filters/context`),
 * and holds the persona and context selection in memory. It mounts only while signed in, so everything here is gone at sign-out.
 */
export function WorkspaceProvider({ userId, children }: { userId: string; children: ReactNode }) {
  const [persona, setPersona] = useState<string | null>(null)
  const [chosen, setChosen] = useState<ContextSelection | null>(null)
  const owner: KeyOwner = { userId, persona }

  const me = useQuery({ queryKey: queryKeys.me({ userId, persona: null }), queryFn: ({ signal }) => getMe(signal) })
  const workspace = useQuery({ queryKey: queryKeys.workspace(owner), queryFn: ({ signal }) => getWorkspace(persona, signal) })
  // The scope choices need portfolio access (the server refuses them otherwise), so a role without it never asks.
  const usesContext = me.data?.data.permissions.includes('PORTFOLIO.READ') ?? false
  const filters = useQuery({ queryKey: queryKeys.filterContext(owner), queryFn: ({ signal }) => getFilterContext(signal), enabled: usesContext })

  const filterData = filters.data?.data
  const configured = workspace.data?.data.defaultFilters
  const selection = useMemo(() => (filterData ? reconcile(chosen ?? withDefaults(defaultSelection(filterData), configured), filterData) : null), [chosen, filterData, configured])

  // The provider re-renders only when a query or the state changes, so the value is built each time rather than memoised.
  const value: WorkspaceValue = {
    owner,
    user: me.data?.data as UserContext | undefined,
    roles: me.data?.data.roles ?? [],
    workspace: workspace.data?.data as WorkspaceData | undefined,
    activePersona: persona ?? workspace.data?.data.activePersonaCode ?? null,
    setPersona: (code) => { setPersona(code); setChosen(null) },
    usesContext,
    filters: filterData as FilterContextData | undefined,
    filtersMeta: (filters.data as Envelope<FilterContextData> | undefined)?.meta,
    selection,
    setSelection: setChosen,
    status: { workspace: workspace.status, filters: filters.status },
    refetch: () => { void workspace.refetch(); void filters.refetch(); void me.refetch() },
  }

  return <WorkspaceContext value={value}>{children}</WorkspaceContext>
}
