import { hasContent, planWidgets, type WidgetKind } from '../logic/widgetModel'
import type { ChartWidgetData, DashboardData, DataTableData, ExceptionSummary, ActionSummary, Widget } from '../../api/types'
import { ChartWidget } from './ChartWidget'
import { DataTable } from './DataTable'
import { ActionQueue, ExceptionList } from './ExceptionList'
import { KpiStrip } from './KpiStrip'
import { RankingList } from './RankingList'
import { toRankingItems } from '../logic/adapt'
import { WidgetFrame } from './WidgetFrame'
import { stateFor, type WidgetState } from '../logic/widgetState'

interface RendererProps {
  dashboard: DashboardData
  /** The envelope's `meta.dataStatus`, applied to every widget unless the widget is empty. */
  dataStatus?: string
  warnings?: readonly string[]
  asOfUtc?: string
  now: number
}

function body(kind: WidgetKind, w: Widget, now: number) {
  switch (kind) {
    case 'kpis': return <KpiStrip cards={w.kpis ?? []} now={now} label={w.title} />
    case 'chart': return <ChartWidget chart={w.chart as ChartWidgetData} />
    case 'table': return <DataTable table={w.table as DataTableData} />
    case 'exceptions': return <ExceptionList title={w.title} items={(w.items ?? []) as unknown as ExceptionSummary[]} now={now} />
    case 'actions': return <ActionQueue title={w.title} items={(w.items ?? []) as unknown as ActionSummary[]} />
    case 'ranking': return <RankingList title={w.title} items={toRankingItems((w.items ?? []) as Record<string, unknown>[])} />
    case 'narrative': return <section><h3 className="chart__title">{w.title}</h3><p>{w.text}</p></section>
  }
}

/** Draws a `DashboardData` payload: its widgets in priority order, each inside the shared state frame. Unknown widget types are not drawn. */
export function WidgetRenderer({ dashboard, dataStatus, warnings, asOfUtc, now }: RendererProps) {
  const plan = planWidgets(dashboard.widgets)
  return (
    <div className="widgets">
      {plan.map(({ widget, kind }) => {
        const empty = !hasContent(kind, widget)
        const state: WidgetState = stateFor({ fetch: 'success', dataStatus, isEmpty: empty })
        return (
          <WidgetFrame key={widget.key} state={state} warnings={warnings} asOfUtc={asOfUtc} now={now}>
            {body(kind, widget, now)}
          </WidgetFrame>
        )
      })}
    </div>
  )
}
