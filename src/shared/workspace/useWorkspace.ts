import { createContext, useContext } from 'react'
import type { QueryStatus } from '@tanstack/react-query'
import type { FilterContextData, Meta, RoleSummary, UserContext, WorkspaceData } from '../api/types'
import type { ContextSelection } from '../context/contextModel'
import type { KeyOwner } from '../api/queryKeys'

export interface WorkspaceValue {
  /** Who is asking: the prefix of every query key. */
  owner: KeyOwner
  user: UserContext | undefined
  /** The personas this user may switch between. */
  roles: readonly RoleSummary[]
  workspace: WorkspaceData | undefined
  /** The persona code in use: the one chosen, else the server's default. */
  activePersona: string | null
  setPersona: (code: string) => void
  /** False for a role with no portfolio access: it has no scope choices, so no filters load and the context bar is hidden. Its dashboards take no filters. */
  usesContext: boolean
  filters: FilterContextData | undefined
  /** The `meta` of the filter response: its status and as-of time feed the freshness label. */
  filtersMeta: Meta | undefined
  /** The context bar's selection, brought into line with the data; null until the filter data loads. */
  selection: ContextSelection | null
  setSelection: (next: ContextSelection) => void
  status: { workspace: QueryStatus; filters: QueryStatus }
  refetch: () => void
}

export const WorkspaceContext = createContext<WorkspaceValue | null>(null)

/** The workspace when there is one: the tools also run in the apps with no Insights workspace (Living, Family, Crew, Leasing, Connect). */
export const useOptionalWorkspace = (): WorkspaceValue | null => useContext(WorkspaceContext)

export function useWorkspace(): WorkspaceValue {
  const v = useContext(WorkspaceContext)
  if (!v) throw new Error('useWorkspace must be used inside WorkspaceProvider')
  return v
}
