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

/** A person's own arrangement of their Home widgets (ENT-007): which of the role's widgets to hide and in what order to show the rest. It can only rearrange or hide what the role already offers. */
export type HomeLayout = { order: string[]; hidden: string[] }

export const EMPTY_LAYOUT: HomeLayout = { order: [], hidden: [] }
export const HOME_LAYOUT_CODE = 'HOME'

/** Reads a stored layout defensively: anything that is not a list of strings is dropped. */
export function parseLayout(raw: unknown): HomeLayout {
  const list = (v: unknown): string[] => (Array.isArray(v) ? v.filter((x): x is string => typeof x === 'string') : [])
  if (!raw || typeof raw !== 'object') return EMPTY_LAYOUT
  const r = raw as Record<string, unknown>
  return { order: list(r.order), hidden: list(r.hidden) }
}

/** The widget keys to draw: the role's keys in the person's order (keys they never placed keep the role's order after them), without the hidden ones. A hidden key the role no longer offers is ignored. */
export function applyLayout(keys: readonly string[], layout: HomeLayout): string[] {
  const offered = new Set(keys)
  const placed = layout.order.filter((k, i) => offered.has(k) && layout.order.indexOf(k) === i)
  const rest = keys.filter((k) => !placed.includes(k))
  const hidden = new Set(layout.hidden)
  return [...placed, ...rest].filter((k) => !hidden.has(k))
}

/** The order the customise panel lists every offered widget in, hidden ones included. */
export function orderedKeys(keys: readonly string[], layout: HomeLayout): string[] {
  const offered = new Set(keys)
  const placed = layout.order.filter((k, i) => offered.has(k) && layout.order.indexOf(k) === i)
  return [...placed, ...keys.filter((k) => !placed.includes(k))]
}

/** Moves one widget a step earlier or later in the full list; the ends stay put. */
export function moveWidget(keys: readonly string[], layout: HomeLayout, key: string, delta: -1 | 1): HomeLayout {
  const all = orderedKeys(keys, layout)
  const i = all.indexOf(key)
  const j = i + delta
  if (i < 0 || j < 0 || j >= all.length) return { ...layout, order: all }
  const next = [...all]
  ;[next[i], next[j]] = [next[j] as string, next[i] as string]
  return { ...layout, order: next }
}

/** Shows or hides one widget. The last visible widget cannot be hidden, so Home is never empty. */
export function setWidgetVisible(keys: readonly string[], layout: HomeLayout, key: string, visible: boolean): HomeLayout {
  const hidden = new Set(layout.hidden.filter((k) => keys.includes(k)))
  if (visible) hidden.delete(key)
  else if (keys.filter((k) => !hidden.has(k)).length > 1) hidden.add(key)
  return { order: orderedKeys(keys, layout), hidden: [...hidden] }
}
