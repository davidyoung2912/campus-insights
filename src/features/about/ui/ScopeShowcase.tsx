import { useState } from 'react'
import type { ChartWidgetData } from '../../../shared/api/types'
import { titleCase } from '../../../shared/ui/titleCase'
import { Telescope } from '../../../shared/ui/icons'
import { ChartLinkProvider } from '../../../shared/widgets/ui/ChartLinkProvider'
import { ChartWidget } from '../../../shared/widgets/ui/ChartWidget'
import type { Shown } from '../domain/datascope/showcase'
import { SiteTable } from './Blocks'
import { SampleWorkspace } from './SampleWorkspace'

const widget = (s: Shown): ChartWidgetData => ({ widgetType: s.chart.kind as ChartWidgetData['widgetType'], title: s.chart.title, description: s.chart.use, series: s.chart.series, xAxisLabel: s.chart.xAxisLabel, yAxisLabel: s.chart.yAxisLabel })

/** Pick a question, see the answer: the app's own charts over made-up figures. */
export function ScopeShowcase({ label, items }: { label: string; items: readonly Shown[] }) {
  const [id, setId] = useState(items[0]?.id)
  const shown = items.find((x) => x.id === id) ?? items[0]
  if (!shown) return null
  return (
    <SampleWorkspace>
      <div className="mk-demo__choices" role="group" aria-label={label}>
        {items.map((x) => <button key={x.id} type="button" className="chip" aria-pressed={x.id === shown.id} onClick={() => setId(x.id)}><Telescope aria-hidden="true" focusable="false" className="btn__icon" />{titleCase(x.label)}</button>)}
      </div>
      <div className="mk-scope" aria-live="polite">
        <div className="mk-scope__ask">
          <p className="mk-tag">The question</p>
          <p className="mk-scope__question">{shown.question}</p>
          <p>{shown.reading}</p>
          <p className="muted">Made-up figures, for this page only.</p>
        </div>
        <ChartLinkProvider><ChartWidget key={shown.id} chart={widget(shown)} headingLevel={3} /></ChartLinkProvider>
      </div>
      {shown.table && <SiteTable caption={'The figures behind: ' + shown.question} head={[...shown.table.head]} rows={shown.table.rows.map((r) => [...r])} />}
    </SampleWorkspace>
  )
}
