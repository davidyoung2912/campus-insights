import { createElement, useState } from 'react'
import type { ChartWidgetData } from '../../../shared/api/types'
import { Button, LinkButton } from '../../../shared/ui/Button'
import { CalendarRange, ChartPie, Columns2, LayoutGrid, LogIn, Presentation, TrendingUp, type LucideIcon } from '../../../shared/ui/icons'
import { ChartLinkProvider } from '../../../shared/widgets/ui/ChartLinkProvider'
import { ChartWidget } from '../../../shared/widgets/ui/ChartWidget'
import { FanChart } from '../../../shared/widgets/ui/FanChart'
import { PortfolioMap } from '../../../shared/widgets/ui/PortfolioMap'
import { PresentationMode } from '../../../shared/widgets/ui/PresentationMode'
import SunburstChart from '../../../shared/widgets/ui/SunburstChart'
import { WorkspaceContext, type WorkspaceValue } from '../../../shared/workspace/useWorkspace'
import type { SitePage } from '../domain/content'
import { CHART_POINTS } from '../domain/latest'
import { FAN_SAMPLE, MAP_SAMPLE, SAMPLE_GROUPS, SUNBURST_SAMPLE, type Sample } from '../domain/samples'
import { Band, Hero, PointGrid } from './Blocks'

/**
 * The charts ask the workspace who is looking and which property is chosen. The About site has neither, so they get an empty one: no Winston step and no page filter,
 * and nothing is fetched.
 */
const NOBODY: WorkspaceValue = {
  owner: { userId: 'about', persona: null }, user: undefined, roles: [], workspace: undefined, activePersona: null, setPersona: () => undefined, usesContext: false,
  filters: undefined, filtersMeta: undefined, selection: null, setSelection: () => undefined, status: { workspace: 'success', filters: 'success' }, refetch: () => undefined,
}

const GROUP_ICONS: Record<string, LucideIcon> = { time: TrendingUp, compare: Columns2, parts: ChartPie, plans: CalendarRange, more: LayoutGrid }

/** The server sends only some kinds; the rest are views a person switches to. The widget accepts them all, so the gallery can open on any of them. */
const widget = (s: Sample): ChartWidgetData => ({ widgetType: s.kind as ChartWidgetData['widgetType'], title: s.title, description: s.use, series: s.series, xAxisLabel: s.xAxisLabel, yAxisLabel: s.yAxisLabel })

const regions = new Map(MAP_SAMPLE.map((m) => [m.label, m.region]))

export default function ChartGallery({ page }: { page: SitePage }) {
  const [presenting, setPresenting] = useState<string | null>(null)
  const shown = SAMPLE_GROUPS.find((g) => g.id === presenting)
  const jumps = [...SAMPLE_GROUPS.map((g) => ({ id: g.id, title: g.title })), { id: 'more', title: 'More views' }]
  return (
    <WorkspaceContext.Provider value={NOBODY}>
      <Hero page={page} pose="graphs" kicker="Charts">
        <div className="row"><LinkButton icon={LogIn} to="/" className="mk-hero__btn">See them on live pages</LinkButton></div>
      </Hero>
      <Band id="try" title="Play with them" lead="These are the app’s own charts over made-up figures. Switch the view, point or tap to read a value, press Show me for what stands out, open the table, or use the ⋮ menu for full screen and a picture.">
        <ul className="mk-jumps">
          {jumps.map((j) => <li key={j.id}><a className="chip" href={`#${j.id}`}>{createElement(GROUP_ICONS[j.id] ?? LayoutGrid, { 'aria-hidden': true, focusable: 'false', className: 'btn__icon' })}{j.title}</a></li>)}
        </ul>
      </Band>
      {SAMPLE_GROUPS.map((g, i) => (
        <Band key={g.id} id={g.id} tone={i % 2 === 0 ? 'warm' : undefined} title={g.title} lead={g.lead}>
          <div className="mk-gallery__bar"><Button icon={Presentation} variant="secondary" onClick={() => setPresenting(g.id)}>Present these charts</Button></div>
          <ChartLinkProvider>
            <div className="mk-gallery">
              {g.samples.map((s) => <ChartWidget key={s.kind} chart={widget(s)} />)}
            </div>
          </ChartLinkProvider>
        </Band>
      ))}
      <Band id="more" title="More views" lead="Three that belong to particular pages: the forecast range, the inventory rings and the region tiles.">
        <div className="mk-gallery">
          <section className="mk-view" aria-labelledby="view-fan">
            <h3 id="view-fan">Forecast with its range</h3>
            <p className="muted">The band is how far off the forecast could reasonably be.</p>
            <FanChart title="Leased occupancy forecast" points={FAN_SAMPLE.points} unit="PERCENT" anchor={FAN_SAMPLE.anchor} />
          </section>
          <section className="mk-view sunburst-host" aria-labelledby="view-sun">
            <h3 id="view-sun">Inventory rings</h3>
            <p className="muted">Beds by building, then by floor plan.</p>
            <SunburstChart rows={SUNBURST_SAMPLE} unit="BEDS" groupNoun="building" partNoun="floor plan" />
          </section>
          <section className="mk-view mk-view--wide" aria-labelledby="view-map">
            <h3 id="view-map">Region tiles</h3>
            <p className="muted">Leased occupancy by property, grouped by region. Darker is higher.</p>
            <PortfolioMap items={MAP_SAMPLE.map((m) => ({ label: m.label, value: m.value, unit: 'PERCENT' }))} regionOf={(item) => regions.get(item.label)} />
          </section>
        </div>
      </Band>
      <Band id="explore" tone="warm" title="What you can do with any of them">
        <PointGrid points={CHART_POINTS} />
      </Band>
      {shown && <PresentationMode slides={shown.samples.map((s) => ({ key: s.kind, title: s.title, node: <ChartWidget chart={widget(s)} headingLevel={3} expanded /> }))} onClose={() => setPresenting(null)} />}
    </WorkspaceContext.Provider>
  )
}
