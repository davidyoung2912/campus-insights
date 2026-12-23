import { createElement, useState } from 'react'
import type { ChartWidgetData } from '../../../shared/api/types'
import { Button, LinkButton } from '../../../shared/ui/Button'
import { CalendarRange, ChartPie, ChartScatter, Columns2, Grid3x3, Images, LayoutGrid, LogIn, MapPin, Presentation, TrendingUp, type LucideIcon } from '../../../shared/ui/icons'
import { PICTURE_KINDS, type FlatKind } from '../../../shared/visual/logic/model'
import { Picture } from '../../../shared/visual/ui/Picture'
import { VisualLinkProvider } from '../../../shared/visual/ui/VisualLinkProvider'
import { ChartLinkProvider } from '../../../shared/widgets/ui/ChartLinkProvider'
import { ChartWidget } from '../../../shared/widgets/ui/ChartWidget'
import { FanChart } from '../../../shared/widgets/ui/FanChart'
import { PortfolioMap } from '../../../shared/widgets/ui/PortfolioMap'
import { PresentationMode } from '../../../shared/widgets/ui/PresentationMode'
import SunburstChart from '../../../shared/widgets/ui/SunburstChart'
import type { SitePage } from '../domain/content'
import { CHART_POINTS, PICTURE_POINTS } from '../domain/latest'
import { FAN_SAMPLE, MAP_SAMPLE, SAMPLE_GROUPS, SUNBURST_SAMPLE, type Sample } from '../domain/samples'
import { Band, Hero, PointGrid } from './Blocks'
import { DetailsView, NextView, SubPages } from './EnginePages'
import { CHARTS_FUTURE, CHARTS_NEXT, CHART_DETAILS, CHART_OVERVIEW } from '../domain/engines'
import { PICTURE_SAMPLES } from '../../../shared/visual/logic/pictureSamples'
import { HERO_LOGOS } from './heroLogos'
import { SampleWorkspace } from './SampleWorkspace'
import { MORE_KINDS } from '../../../shared/widgets/logic/formsMore'
import { PICTURE_FORM_KINDS } from '../../../shared/widgets/logic/pictureForms'
import { SiteTable } from './Blocks'

const GROUP_ICONS: Record<string, LucideIcon> = { time: TrendingUp, compare: Columns2, parts: ChartPie, plans: CalendarRange, spread: ChartScatter, mix: Grid3x3, places: MapPin, beside: Images, more: LayoutGrid }

/** The server sends only some kinds; the rest are views a person switches to. The widget accepts them all, so the gallery can open on any of them. */
const widget = (s: Sample): ChartWidgetData => ({ widgetType: s.kind as ChartWidgetData['widgetType'], title: s.title, description: s.use, series: s.series, xAxisLabel: s.xAxisLabel, yAxisLabel: s.yAxisLabel })

const newer = SAMPLE_GROUPS.flatMap((g) => g.samples).filter((s) => ([...MORE_KINDS, ...PICTURE_FORM_KINDS] as readonly string[]).includes(s.kind))

const PICTURE_USES: Record<FlatKind, string> = {
  journey: 'Where someone is in a longer path, and what comes next.',
  flow: 'The steps a request goes through.',
  steps: 'Done, current and still to come.',
  timeline: 'Dated events against today.',
  rail: 'Charges and due dates in order.',
  span: 'Periods that overlap, and which end soon.',
  calendar: 'Which days have something on them.',
  lanes: 'Who is booked at what hour.',
  ring: 'How much of a checklist is left.',
  split: 'One amount and where its parts went.',
  bars: 'A few amounts against their targets.',
  dots: 'Each payment or event as its own mark.',
  tiles: 'Every unit at once, by colour and symbol.',
  arrows: 'Who owes whom.',
}
// The development gallery's made-up values, without the links to its own list rows.
const flatPictures = PICTURE_KINDS.map((kind) => {
  const data = PICTURE_SAMPLES.find((d) => d.kind === kind)!
  return { kind, data: { ...data, marks: data.marks.map((m) => ({ ...m, row: undefined })) } }
})

const regions = new Map(MAP_SAMPLE.map((m) => [m.label, m.region]))

function Examples() {
  const [presenting, setPresenting] = useState<string | null>(null)
  const shown = SAMPLE_GROUPS.find((g) => g.id === presenting)
  const jumps = [...SAMPLE_GROUPS.map((g) => ({ id: g.id, title: g.title })), { id: 'beside', title: 'Pictures beside the lists' }, { id: 'more', title: 'More views' }]
  return (
    <SampleWorkspace>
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
      <Band id="beside" title="Pictures beside the lists" lead={`${flatPictures.length} small pictures the apps draw next to a list or table, apart from the chart views. Choose a mark for its details, or view the same facts as a list.`}>
        <VisualLinkProvider>
          <ul className="mk-gallery mk-gallery--pictures">
            {flatPictures.map(({ kind, data }) => (
              <li key={kind} className="mk-view">
                <p className="muted">{PICTURE_USES[kind]}</p>
                <Picture id={`about-${kind}`} data={data} />
              </li>
            ))}
          </ul>
        </VisualLinkProvider>
      </Band>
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
      {shown && <PresentationMode slides={shown.samples.map((s) => ({ key: s.kind, title: s.title, node: <ChartWidget chart={widget(s)} headingLevel={3} expanded /> }))} onClose={() => setPresenting(null)} />}
    </SampleWorkspace>
  )
}

export default function ChartGallery({ page }: { page: SitePage }) {
  const overview = (
    <>
      <Band id="ch-over" title="Charts that lead somewhere" lead="Every chart answers a question, says how sure it is and offers what to do next."><PointGrid points={CHART_OVERVIEW} /></Band>
      <Band id="newer" title={`${newer.length} newer forms`} lead="Added with the latest work, for shapes a bar or a line cannot show honestly: spread, survival, uptime, site plans, critical paths, towers, terrain and more. Each comes with a table that says the same thing.">
        <SiteTable caption="The newer chart forms and the question each answers" head={['Form', 'Question it answers']} rows={newer.map((s) => [s.title, s.use])} />
      </Band>
      <Band id="explore" tone="warm" title="What you can do with any of them"><PointGrid points={CHART_POINTS} /></Band>
      <Band id="pictures" title="Pictures beside the lists" lead="Campus One’s apps also draw dates, stages, places and small counts as pictures. Each sits with its list or table, which stays."><PointGrid points={PICTURE_POINTS} /></Band>
    </>
  )
  return (
    <>
      <Hero page={page} pose="graphs" kicker="Charts" logo={HERO_LOGOS.charts}>
        <div className="row"><LinkButton icon={LogIn} to="/sign-in" className="mk-hero__btn">See them on live pages</LinkButton></div>
      </Hero>
      <SubPages label="Chart sections" overview={overview}
        details={<DetailsView name="Charts" blocks={CHART_DETAILS} intro="What the charts can accomplish, including how Mycroft and Winston work through them." />}
        next={<NextView name="Charts" planned={CHARTS_NEXT} plannedLead="What the charts plan still has to deliver." future={CHARTS_FUTURE} futureLead="Where the charts could go once the plan is done." />}
        examples={<Examples />} />
    </>
  )
}
