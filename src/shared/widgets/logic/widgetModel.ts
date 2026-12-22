/** Maps a `DashboardData` payload to an ordered list of things to draw. Unknown widget types are dropped, never guessed at. */
import { KIND_LABEL } from './chartViews'

export type WidgetKind = 'kpis' | 'chart' | 'table' | 'exceptions' | 'actions' | 'narrative' | 'ranking'

export interface WidgetLike {
  key: string
  widgetType: string
  title: string
  priority?: number
  visible?: boolean
  kpis?: readonly unknown[]
  chart?: unknown
  table?: unknown
  text?: string
  items?: readonly unknown[]
}

/** Every chart kind the library draws is a chart widget, so a new form cannot be dropped from a dashboard by being left off a second list. */
const KIND: Readonly<Record<string, WidgetKind>> = {
  ...Object.fromEntries(Object.keys(KIND_LABEL).map((k) => [k, 'chart' as const])),
  KPI_STRIP: 'kpis', TABLE: 'table', EXCEPTION_LIST: 'exceptions', ACTION_QUEUE: 'actions', NARRATIVE: 'narrative', RANKING: 'ranking',
}

export const kindOf = (widgetType: string): WidgetKind | null => KIND[widgetType] ?? null

/** Visible widgets with a known type, lowest priority number first (the server's order breaks ties); `visible: false` is respected. */
export function planWidgets<W extends WidgetLike>(widgets: readonly W[]): { widget: W; kind: WidgetKind }[] {
  return widgets
    .map((widget, i) => ({ widget, i, kind: kindOf(widget.widgetType) }))
    .filter((x): x is { widget: W; i: number; kind: WidgetKind } => x.kind !== null && x.widget.visible !== false)
    .sort((a, b) => (a.widget.priority ?? 1000) - (b.widget.priority ?? 1000) || a.i - b.i)
    .map(({ widget, kind }) => ({ widget, kind }))
}

/** A widget with its payload missing renders as Empty, not as a crash. */
export function hasContent(kind: WidgetKind, w: WidgetLike): boolean {
  switch (kind) {
    case 'kpis': return (w.kpis?.length ?? 0) > 0
    case 'chart': return !!w.chart
    case 'table': return !!w.table
    case 'narrative': return !!w.text?.trim()
    default: return (w.items?.length ?? 0) > 0
  }
}

/** Only internal links: a route from the server must start with one slash. Anything else is not linked. */
export const safeRoute = (route?: string): string | undefined => (route && route.startsWith('/') && !route.startsWith('//') ? route : undefined)
