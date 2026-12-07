import type { DashboardData, WorkspaceData } from '../../../shared/api/types'

/** The composite dashboards a persona's Home tab can be. The server names one in the workspace configuration; a name this app does not know means the plain Home. */
export type HomeDashboard = 'executive' | 'operations' | 'finance' | 'asset' | 'facilities' | 'marketing' | 'procurement' | 'development' | 'partnerships' | 'investor' | 'legal'

/** Pages with no scope filters (a vehicle is reached by grant, not by region or property): they load without the context bar. */
export const isStandalone = (page: HomeDashboard): boolean => page === 'investor' || page === 'legal'

const KNOWN: readonly HomeDashboard[] = ['executive', 'operations', 'finance', 'asset', 'facilities', 'marketing', 'procurement', 'development', 'partnerships', 'investor', 'legal']

export function homeDashboardOf(workspace: Pick<WorkspaceData, 'homeDashboard'> | undefined): HomeDashboard | null {
  return KNOWN.find((k) => k === workspace?.homeDashboard) ?? null
}

/** Whether the server's configuration lists an action for this persona. This only decides what is offered; the server enforces the permission on the endpoint. */
export const canDo = (workspace: Pick<WorkspaceData, 'permittedActions'> | undefined, action: string): boolean => !!workspace?.permittedActions?.includes(action)

/**
 * Keeps the widgets the workspace configuration names and puts them in the configured order (the priority is rewritten to match), so changing a persona's
 * widget set is a server configuration change. An empty or missing list means "everything the dashboard sent, in its own order". A key the dashboard did not send is skipped.
 */
export function arrangeWidgets(dashboard: DashboardData, keys: readonly string[] | undefined): DashboardData {
  if (!keys || keys.length === 0) return dashboard
  const byKey = new Map(dashboard.widgets.map((w) => [w.key, w]))
  const widgets = keys.flatMap((key, i) => {
    const w = byKey.get(key)
    return w ? [{ ...w, priority: (i + 1) * 10 }] : []
  })
  return { ...dashboard, widgets }
}
