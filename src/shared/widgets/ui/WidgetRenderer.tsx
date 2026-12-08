import { hasContent, planWidgets, type WidgetKind } from '../logic/widgetModel'
import type { ChartWidgetData, DashboardData, DataTableData, ExceptionSummary, ActionSummary, Widget } from '../../api/types'
import { ChartWidget } from './ChartWidget'
import { DataTable } from './DataTable'
import { WaterfallChart } from './WaterfallChart'
import type { BridgeRowInput } from '../logic/waterfall'
import { ActionQueue, ExceptionList } from './ExceptionList'
import { KpiStrip } from './KpiStrip'
import { Scorecard } from './Scorecard'
import { RankingList } from './RankingList'
import { toRankingItems } from '../logic/adapt'
import { WidgetBoundary } from './WidgetBoundary'
import { WidgetFrame } from './WidgetFrame'
import { stateFor, type WidgetState } from '../logic/widgetState'
import { useState } from 'react'
import { Button } from '../../ui/Button'
import { Presentation } from '../../ui/icons'
import { PresentationMode } from './PresentationMode'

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
  /** On Home the persona's own strip of figures is drawn as a scorecard, worst first. */
  scorecard?: boolean
}

function body(kind: WidgetKind, w: Widget, now: number, asOfUtc?: string, scorecard?: boolean) {
  switch (kind) {
    case 'kpis': return scorecard && w.key.endsWith('-kpis') ? <Scorecard cards={w.kpis ?? []} /> : <KpiStrip cards={w.kpis ?? []} now={now} label={w.title} />
    case 'chart': return <ChartWidget chart={w.chart as ChartWidgetData} asOfUtc={asOfUtc} />
    case 'table': {
      const table = w.table as DataTableData
      const bridge = w.key === 'noi-bridge' ? table.rows.map((r) => ({ step: String(r.step ?? ''), impact: typeof r.impact === 'number' ? r.impact : null, budget: typeof r.budget === 'number' ? r.budget : null, actual: typeof r.actual === 'number' ? r.actual : null })) as BridgeRowInput[] : null
      return <>{bridge && <WaterfallChart rows={bridge} />}<DataTable table={table} exportKey={w.key} /></>
    }
    case 'exceptions': return <ExceptionList title={w.title} items={(w.items ?? []) as unknown as ExceptionSummary[]} now={now} />
    case 'actions': return <ActionQueue title={w.title} items={(w.items ?? []) as unknown as ActionSummary[]} />
    case 'ranking': return <RankingList title={w.title} items={toRankingItems((w.items ?? []) as Record<string, unknown>[])} />
    case 'narrative': return <section><h3 className="chart__title">{w.title}</h3><p>{w.text}</p></section>
  }
}

/** Draws a `DashboardData` payload: its widgets in priority order, each inside the shared state frame. Unknown widget types are not drawn. */
export function WidgetRenderer({ dashboard, dataStatus, warnings, asOfUtc, now, onReload, reloading, scorecard }: RendererProps) {
  const plan = planWidgets(dashboard.widgets)
  const [presenting, setPresenting] = useState(false)
  const slides = plan.filter(({ widget, kind }) => (kind === 'chart' || kind === 'kpis' || kind === 'ranking' || kind === 'table') && hasContent(kind, widget)).map(({ widget, kind }) => ({ key: widget.key, title: widget.title, node: body(kind, widget, now, asOfUtc, scorecard) }))
  return (
    <div className="widgets">
      {slides.length > 0 && (
        <div className="widgets__bar">
          <Button variant="secondary" icon={Presentation} onClick={() => setPresenting(true)}>Present this page</Button>
        </div>
      )}
      {presenting && <PresentationMode slides={slides} onClose={() => setPresenting(false)} />}
      {plan.map(({ widget, kind }) => {
        const empty = !hasContent(kind, widget)
        const state: WidgetState = stateFor({ fetch: 'success', dataStatus, isEmpty: empty })
        return (
          <WidgetBoundary key={widget.key}>
            <WidgetFrame state={state} warnings={warnings} asOfUtc={asOfUtc} now={now} onReload={onReload} reloading={reloading}>
              {body(kind, widget, now, asOfUtc, scorecard)}
            </WidgetFrame>
          </WidgetBoundary>
        )
      })}
    </div>
  )
}
