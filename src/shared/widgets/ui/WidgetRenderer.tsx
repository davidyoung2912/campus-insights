import type { ReactNode } from 'react'
import type { DashboardData } from '../../api/types'
import { groupSections, worthSections } from '../../sections/sectionModel'
import { SECTION_PLANS } from '../../sections/sectionPlans'
import { planWidgets } from '../logic/widgetModel'
import { WidgetBoard } from './WidgetBoard'

interface RendererProps {
  dashboard: DashboardData
  /** The envelope's `meta.dataStatus`, applied to every widget unless the widget is empty. */
  dataStatus?: string
  warnings?: readonly string[]
  asOfUtc?: string
  now: number
  /** Passed to the Stale and Partial notices as their Reload button. */
  onReload?: () => void
  reloading?: boolean
  /** Blocks the screen adds to the page, by the id of the section they belong in (see `sectionPlans.ts`). On a page without sections they follow the widgets, in the order given. */
  extras?: Readonly<Record<string, ReactNode>>
  /** Each scope (one property, say) remembers its own section choices. */
  sectionScope?: string
}

/**
 * Draws a `DashboardData` payload: its widgets in priority order, all full width. A long page of a known dashboard is grouped under headed sections the person can collapse and reorder.
 * Unknown widget types are not drawn.
 */
export function WidgetRenderer({ dashboard, extras, sectionScope, ...state }: RendererProps) {
  const cells = planWidgets(dashboard.widgets).map(({ widget }) => ({ id: widget.key, widget, ...state }))
  const plan = SECTION_PLANS[dashboard.dashboardCode]
  const planned = plan ? groupSections(plan, cells.map((c) => c.id), Object.keys(extras ?? {})) : []
  if (!worthSections(planned)) return <><WidgetBoard cells={cells} />{Object.values(extras ?? {})}</>
  const sizeOf = (key: string) => { const w = dashboard.widgets.find((x) => x.key === key); return w?.table?.rows.length ?? w?.items?.length ?? 0 }
  return <WidgetBoard cells={cells} page={dashboard.dashboardCode.toLowerCase()} scope={sectionScope} sections={planned.map((s) => ({ id: s.id, title: s.title, icon: s.icon, cellIds: s.keys, extra: s.extra ? extras?.[s.id] : undefined, badge: s.badge && sizeOf(s.badge.key) > 0 ? { count: sizeOf(s.badge.key), noun: s.badge.noun, attention: s.badge.attention } : undefined }))} />
}
