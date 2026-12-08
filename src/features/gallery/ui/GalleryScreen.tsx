import { useState } from 'react'
import { Banner } from '../../../shared/ui/Banner'
import { Compass, Images, Palette } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { ChartWidget } from '../../../shared/widgets/ui/ChartWidget'
import { DataTable } from '../../../shared/widgets/ui/DataTable'
import { ActionQueue, ExceptionList } from '../../../shared/widgets/ui/ExceptionList'
import { KpiStrip } from '../../../shared/widgets/ui/KpiStrip'
import { RankingList } from '../../../shared/widgets/ui/RankingList'
import { TrustBadge } from '../../../shared/widgets/ui/TrustBadge'
import { WidgetFrame } from '../../../shared/widgets/ui/WidgetFrame'
import { WidgetRenderer } from '../../../shared/widgets/ui/WidgetRenderer'
import type { WidgetState } from '../../../shared/widgets/logic/widgetState'
import { ACTIONS, AREA, BAR, DASHBOARD, EMPTY_CHART, EXCEPTIONS, FUNNEL, KPIS, LINE, RANKING, STACKED, TABLE } from '../fixtures'

const STATES: readonly WidgetState[] = ['ready', 'loading', 'empty', 'error', 'unauthorized', 'stale', 'partial', 'illustrative']
const NOW = Date.parse('2026-12-06T12:00:00Z')

/** Dev-only gallery: every widget, and every state a widget can be in, from fixed fixtures. Not routed in a production build. */
export default function GalleryScreen() {
  const [state, setState] = useState<WidgetState>('ready')
  const [code, setCode] = useState('server')
  return (
    <>
      <PageHeader title="Widget gallery" subtext="Development only: every widget in every state" icon={Compass} back />
      <div className="page">
        <Banner kind="info" title="Fixtures only">These widgets read fixed sample data in the source, not the API. Pick a state to wrap each widget in it.</Banner>
        <div className="gallery-controls" role="group" aria-label="Widget state">
          {STATES.map((s) => <button key={s} type="button" className="chip" aria-pressed={state === s} onClick={() => setState(s)}><Images aria-hidden="true" focusable="false" className="btn__icon" />{s}</button>)}
        </div>
        {state === 'error' && (
          <div className="gallery-controls" role="group" aria-label="Error kind">
            {['server', 'offline', 'rateLimited', 'invalid'].map((c) => <button key={c} type="button" className="chip" aria-pressed={code === c} onClick={() => setCode(c)}><Palette aria-hidden="true" focusable="false" className="btn__icon" />{c}</button>)}
          </div>
        )}
        <div className="widgets">
          <Framed state={state} code={code}><KpiStrip cards={KPIS} now={NOW} /></Framed>
          <Framed state={state} code={code}><ChartWidget chart={LINE} /></Framed>
          <Framed state={state} code={code}><ChartWidget chart={AREA} /></Framed>
          <Framed state={state} code={code}><ChartWidget chart={BAR} /></Framed>
          <Framed state={state} code={code}><ChartWidget chart={STACKED} /></Framed>
          <Framed state={state} code={code}><ChartWidget chart={FUNNEL} /></Framed>
          <Framed state={state} code={code}><ChartWidget chart={EMPTY_CHART} /></Framed>
          <Framed state={state} code={code}><DataTable table={TABLE} /></Framed>
          <Framed state={state} code={code}><RankingList title="Occupancy ranking" items={RANKING} /></Framed>
          <Framed state={state} code={code}><ExceptionList title="Priority exceptions" items={EXCEPTIONS} now={NOW} /></Framed>
          <Framed state={state} code={code}><ActionQueue title="Action queue" items={ACTIONS} /></Framed>
        </div>
        <h2>Trust badges</h2>
        <p className="item__meta">
          {['CURRENT', 'ILLUSTRATIVE', 'UNCERTIFIED', 'STALE', 'PARTIAL', 'UNAVAILABLE'].map((s) => <TrustBadge key={s} status={s} />)}
        </p>
        <h2>Rendered from a dashboard payload</h2>
        <WidgetRenderer dashboard={DASHBOARD} dataStatus="CURRENT" now={NOW} />
      </div>
    </>
  )
}

function Framed({ state, code, children }: { state: WidgetState; code: string; children: React.ReactNode }) {
  return (
    <WidgetFrame state={state} errorCode={code} reference="DEMO-1234" warnings={['Occupancy is missing for one property.']} asOfUtc="2026-12-04T06:00:00Z" now={NOW} onRetry={() => undefined}>
      {children}
    </WidgetFrame>
  )
}
