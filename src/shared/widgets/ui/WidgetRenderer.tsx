import type { DashboardData } from '../../api/types'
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
}

/** Draws a `DashboardData` payload: its widgets in priority order, all full width. Unknown widget types are not drawn. */
export function WidgetRenderer({ dashboard, ...state }: RendererProps) {
  return <WidgetBoard cells={planWidgets(dashboard.widgets).map(({ widget }) => ({ id: widget.key, widget, ...state }))} />
}
