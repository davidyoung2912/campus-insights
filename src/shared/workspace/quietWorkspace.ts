/**
 * A workspace for an app that has none (Campus Leasing's and Living's teams): it names who is asking, for query keys, and holds no Insights context, so shared charts
 * draw with no preferences, comments or Dig in.
 */
import type { WorkspaceValue } from './useWorkspace'

export const quietWorkspace = (userId: string): WorkspaceValue => ({
  owner: { userId, persona: null }, user: undefined, roles: [], workspace: undefined, activePersona: null, setPersona: () => {}, usesContext: false,
  filters: undefined, filtersMeta: undefined, selection: null, setSelection: () => {}, status: { workspace: 'success', filters: 'success' }, refetch: () => {},
})
