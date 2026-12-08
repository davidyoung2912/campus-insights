import type { ReactNode } from 'react'
import { WorkspaceContext, type WorkspaceValue } from '../../../shared/workspace/useWorkspace'

/**
 * The app's charts and scorecard ask the workspace who is looking and which property is chosen. The About site has neither, so previews get an empty one: no Winston
 * step, no action button and no page filter, and nothing is fetched.
 */
const NOBODY: WorkspaceValue = {
  owner: { userId: 'about', persona: null }, user: undefined, roles: [], workspace: undefined, activePersona: null, setPersona: () => undefined, usesContext: false,
  filters: undefined, filtersMeta: undefined, selection: null, setSelection: () => undefined, status: { workspace: 'success', filters: 'success' }, refetch: () => undefined,
}

export function SampleWorkspace({ children }: { children: ReactNode }) {
  return <WorkspaceContext.Provider value={NOBODY}>{children}</WorkspaceContext.Provider>
}
