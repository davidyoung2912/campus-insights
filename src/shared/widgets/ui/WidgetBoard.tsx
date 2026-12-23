import { useState, type ReactNode } from 'react'
import type { ActionSummary, ChartWidgetData, DataTableData, ExceptionSummary, Widget } from '../../api/types'
import { Button } from '../../ui/Button'
import { Presentation } from '../../ui/icons'
import type { SectionBadge, SectionIconName } from '../../sections/sectionModel'
import { SectionedPage } from '../../sections/SectionedPage'
import { toRankingItems } from '../logic/adapt'
import type { BridgeRowInput } from '../logic/waterfall'
import { kindOf, hasContent, type WidgetKind } from '../logic/widgetModel'
import { stateFor } from '../logic/widgetState'
import { ChartFindings } from './ChartFindings'
import { ChartRecommendations } from './ChartRecommendations'
import { ChartWidget } from './ChartWidget'
import { DataTable } from './DataTable'
import { ActionQueue, ExceptionList } from './ExceptionList'
import { KpiStrip } from './KpiStrip'
import { PresentationMode } from './PresentationMode'
import { RankingList } from './RankingList'
import { Scorecard } from './Scorecard'
import { WaterfallChart } from './WaterfallChart'
import { WidgetBoundary } from './WidgetBoundary'
import { WidgetFrame } from './WidgetFrame'
import { DIG_RANKINGS } from '../../datascope/digIn'

/** One tile: the widget and the state of the page it came from, so each keeps its own trust status and as-of time. */
export interface BoardCell {
  id: string
  /** Absent while its page is loading or failed, or when the page sent no such widget. */
  widget?: Widget
  fetch?: 'pending' | 'error' | 'success'
  errorCode?: string
  reference?: string
  dataStatus?: string
  warnings?: readonly string[]
  asOfUtc?: string
  now: number
  onReload?: () => void
  reloading?: boolean
  half?: boolean
  /** A line above the tile, for a widget borrowed from another page. */
  caption?: ReactNode
  /** The persona's own strip of figures is drawn as a scorecard, worst first. */
  scorecard?: boolean
}

function body(kind: WidgetKind, w: Widget, now: number, asOfUtc?: string, scorecard?: boolean) {
  switch (kind) {
    case 'kpis': return scorecard && w.key.endsWith('-kpis') ? <Scorecard cards={w.kpis ?? []} /> : <KpiStrip cards={w.kpis ?? []} now={now} label={w.title} />
    case 'chart': return <ChartWidget chart={w.chart as ChartWidgetData} asOfUtc={asOfUtc} />
    case 'table': {
      const table = w.table as DataTableData
      const bridge = w.key === 'noi-bridge' ? table.rows.map((r) => ({ step: String(r.step ?? ''), impact: typeof r.impact === 'number' ? r.impact : null, budget: typeof r.budget === 'number' ? r.budget : null, actual: typeof r.actual === 'number' ? r.actual : null })) as BridgeRowInput[] : null
      return <>{bridge && <WaterfallChart rows={bridge} />}<DataTable table={table} exportKey={w.key} />{bridge && <><ChartFindings metricCode="FIN-007" /><ChartRecommendations metricCode="FIN-007" /></>}</>
    }
    case 'exceptions': return <ExceptionList title={w.title} items={(w.items ?? []) as unknown as ExceptionSummary[]} now={now} />
    case 'actions': return <ActionQueue title={w.title} items={(w.items ?? []) as unknown as ActionSummary[]} />
    case 'ranking': return <RankingList title={w.title} metricCode={DIG_RANKINGS[w.key]} items={toRankingItems((w.items ?? []) as Record<string, unknown>[])} />
    case 'narrative': return <section><h3 className="chart__title">{w.title}</h3><p>{w.text}</p></section>
  }
}

const PRESENTABLE: readonly WidgetKind[] = ['chart', 'kpis', 'ranking', 'table']

/** A page section on the board: the tiles (by cell id) that belong in it, and an optional extra block the screen supplies for it. */
export interface BoardSection { id: string; title: string; icon: SectionIconName; cellIds: readonly string[]; extra?: ReactNode; badge?: SectionBadge }

/**
 * Draws tiles in order, each inside the shared state frame, with Present this page. From 1024px a half-width tile shares its row. With `sections` (and the page code that keys the
 * person's saved choices) the tiles are grouped under collapsible, re-orderable headings; Present this page still walks every tile, in the order shown.
 */
export function WidgetBoard({ cells, sections, page, scope }: { cells: readonly BoardCell[]; sections?: readonly BoardSection[]; page?: string; scope?: string }) {
  const [presenting, setPresenting] = useState(false)
  const cellNode = (c: BoardCell) => {
    const kind = c.widget ? kindOf(c.widget.widgetType) : null
    const empty = !c.widget || !kind || !hasContent(kind, c.widget)
    const state = stateFor({ fetch: c.fetch ?? 'success', errorCode: c.errorCode, dataStatus: c.dataStatus, isEmpty: empty })
    return (
      <div key={c.id} className={c.half ? 'widgets__cell widgets__cell--half' : 'widgets__cell'}>
        {c.caption}
        <WidgetBoundary>
          <WidgetFrame state={state} errorCode={c.errorCode} reference={c.reference} warnings={c.warnings} asOfUtc={c.asOfUtc} now={c.now} onRetry={c.onReload} onReload={c.onReload} reloading={c.reloading}>
            {c.widget && kind && body(kind, c.widget, c.now, c.asOfUtc, c.scorecard)}
          </WidgetFrame>
        </WidgetBoundary>
      </div>
    )
  }
  const byId = new Map(cells.map((c) => [c.id, c]))
  const shown = sections && page ? sections.flatMap((s) => s.cellIds.flatMap((id) => byId.get(id) ?? [])) : cells
  const slides = shown.flatMap((c) => {
    const kind = c.widget && kindOf(c.widget.widgetType)
    return c.widget && kind && PRESENTABLE.includes(kind) && hasContent(kind, c.widget) ? [{ key: c.id, title: c.widget.title, node: body(kind, c.widget, c.now, c.asOfUtc, c.scorecard) }] : []
  })
  const bar = (
    <>
      {slides.length > 0 && (
        <div className="widgets__bar">
          <Button variant="secondary" icon={Presentation} onClick={() => setPresenting(true)}>Present this page</Button>
        </div>
      )}
      {presenting && <PresentationMode slides={slides} onClose={() => setPresenting(false)} />}
    </>
  )
  if (sections && page) {
    return (
      <div className="widgets">
        {bar}
        <SectionedPage page={page} scope={scope} items={sections.map((s) => ({
          id: s.id, title: s.title, icon: s.icon, badge: s.badge,
          node: (
            <>
              {s.cellIds.length > 0 && <div className="widgets widgets--board">{s.cellIds.flatMap((id) => byId.get(id) ?? []).map(cellNode)}</div>}
              {s.extra}
            </>
          ),
        }))} />
      </div>
    )
  }
  return (
    <div className="widgets widgets--board">
      {bar}
      {cells.map(cellNode)}
    </div>
  )
}
