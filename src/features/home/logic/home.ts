import type { WorkspaceData } from '../../../shared/api/types'

/** The composite dashboards a persona's Home tab can be. The server names one in the workspace configuration; a name this app does not know means the plain Home. */
export type HomeDashboard = 'executive' | 'operations' | 'finance' | 'asset' | 'facilities' | 'marketing' | 'procurement' | 'development' | 'partnerships' | 'investor' | 'legal' | 'regional' | 'leasing' | 'property' | 'platform'

/** Pages with no scope filters (a vehicle is reached by grant, not by region or property; the platform has no scope): they load without the context bar. */
export const isStandalone = (page: HomeDashboard): boolean => page === 'investor' || page === 'legal' || page === 'platform'

const KNOWN: readonly HomeDashboard[] = ['executive', 'operations', 'finance', 'asset', 'facilities', 'marketing', 'procurement', 'development', 'partnerships', 'investor', 'legal', 'regional', 'leasing', 'property', 'platform']

export function homeDashboardOf(workspace: Pick<WorkspaceData, 'homeDashboard'> | undefined): HomeDashboard | null {
  return KNOWN.find((k) => k === workspace?.homeDashboard) ?? null
}
