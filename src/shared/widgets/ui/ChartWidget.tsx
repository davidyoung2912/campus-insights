/* The plot is a keyboard-operable explorer (role=application: arrow keys, Enter, Escape, with a live readout), which the two rules below do not model. */
/* oxlint-disable jsx-a11y/no-noninteractive-element-interactions, jsx-a11y/no-noninteractive-tabindex */
import { createElement, lazy, Suspense, useId, useRef, useState, type KeyboardEvent, type MouseEvent as ReactMouseEvent, type PointerEvent, type ReactNode } from 'react'
import { areaPath, categories, drillTargets, propertyIdFromRoute, funnelSteps, groupedBars, linePath, segments, stackedBars, targetAt, stackedSeriesForScale, textAlternative, tickLayout, valueAt, xPositions, yScale, type Box, type ChartKind, type ChartSeriesInput, type PlotKind } from '../logic/chart'
import { chartInsights, isMarked, type Mark } from '../logic/chartInsight'
import { endLabels, extremes } from '../logic/chartAnnotate'
import { linkedIndex, sameLabel } from '../logic/chartLink'
import { useChartLink } from './ChartLinkContext'
import { useChartPick } from './ChartPickContext'
import { ChartMenu } from './ChartMenu'
import { monthRange } from '../../datascope/digIn'
import { useDigIn } from '../../datascope/useDigIn'
import { ChartDepth } from './ChartDepth'
import { ChartFindings } from './ChartFindings'
import { ChartRecommendations } from './ChartRecommendations'
import { Dialog } from '../../ui/Dialog'
import { Telescope, ChartColumn, CalendarRange, History, Funnel as FunnelIcon, ChartLine, ChartArea, ChartColumnStacked, Layers, ChartBar, ChartPie, Grid3x3, LayoutDashboard, Workflow, ChartScatter, Target, TrendingUp, LayoutGrid, Radar, CalendarDays, type LucideIcon, SlidersHorizontal, ArrowLeftRight, Columns2, CalendarCheck, Minus, MapPin, DoorOpen, ListOrdered, CalendarClock, Building2, Gauge } from '../../ui/icons'
import { useFlat } from '../../visual/ui/useFlat'
import '../../../styles/visuals.css'
import { ChartFilterBar } from './ChartFilterBar'
import { useLocation } from 'react-router'
import { useQuery } from '@tanstack/react-query'
import { listThreadMarks } from '../../api/threadEndpoints'
import { notesFor } from '../logic/chartNotes'
import { ChartNotedContext, useChartNoted } from './ChartNotedContext'
import { ChartNotes } from './ChartNotes'
import { useViewPrefs } from './useViewPrefs'
import { hasViewPrefs, readViewPrefs, viewKey } from '../logic/viewPrefs'
import { applyFilters, filterCapabilities, isDefaultFilters, type ViewFilters } from '../logic/viewFilters'
import { compatibleKinds, cumulativeSeries, donutSlices, hbarRows, heatGrid, KIND_LABEL, brushRange, zoomChoices, zoomRange, type ZoomRange } from '../logic/chartViews'
import { formatDate, formatValue, NOT_AVAILABLE } from '../logic/format'
import { Link } from 'react-router'
import { useWorkspace } from '../../workspace/useWorkspace'
import { InsightPanel } from './InsightPanel'
import { InsightDetail } from './InsightDetail'
import { useHighlight } from './useHighlight'
import type { ChartWidgetData } from '../../api/types'
import { toSeries } from '../logic/adapt'
import { formSummary, formTable, isForm, type FormTable } from '../logic/forms'
import { formInsights } from '../logic/formInsights'
import { asBuilding, isPictureForm } from '../logic/pictureForms'
import { bandIndex, nearestIndex, pinNext, readoutAt, reconcileHidden, soloSeries, stepIndex, toggleSeries, toViewX } from '../logic/chartInteraction'
import { TableWrap } from '../../ui/TableWrap'

const KIND_ICONS: Record<ChartKind, LucideIcon> = {
  LINE: ChartLine, AREA: ChartArea, BAR: ChartColumn, STACKED_BAR: ChartColumnStacked, STACKED_AREA: Layers, FUNNEL: FunnelIcon, HBAR: ChartBar, DONUT: ChartPie,
  HEATMAP: Grid3x3, TREEMAP: LayoutDashboard, SANKEY: Workflow, SCATTER: ChartScatter, BULLET: Target, SLOPE: TrendingUp, MULTIPLES: LayoutGrid, RADAR: Radar, CALENDAR: CalendarDays,
  PARETO: ChartBar, CONTROL: ChartLine, RANGE: ChartBar, TIMELINE: CalendarRange, GRID: Grid3x3, STATUS: LayoutGrid, STACK: Layers, WATERFALL: ChartColumn,
  SURVIVAL: ChartLine, BOXPLOT: SlidersHorizontal, HISTOGRAM: ChartColumn, DUMBBELL: ArrowLeftRight, DIVERGING: Columns2, BUMP: TrendingUp, TORNADO: ChartBar, MARIMEKKO: LayoutDashboard,
  BUBBLE: ChartScatter, PUNCHCARD: Grid3x3, UPTIME: CalendarCheck, STRIP: Minus, WAFFLE: LayoutGrid, HORIZON: ChartArea, SITEPLAN: MapPin, ROOMBOARD: DoorOpen, CRITICALPATH: Workflow,
  PROCESSMAP: Workflow, METRICTREE: ListOrdered, SCHEDULEBOARD: CalendarClock,
  SKYLINE: Building2, BUILDING: Building2, TERRAIN: Grid3x3, RIVER: Workflow, FLOWMAP: Workflow, STAIRS: ChartColumn, DAYTHEATRE: CalendarClock, DIAL: Target, GAUGE: Gauge, SWIMLANES: Columns2,
}

const W = 640
const H = 280
const BOX: Box = { width: W, height: H, left: 52, right: 12, top: 12, bottom: 34 }
/** Series colours (theme tokens, each at least 3:1 on the page) plus a dash pattern, so series differ without colour. */
const COLOURS = ['var(--primary)', 'var(--teal)', 'var(--pink)', 'var(--plum)', 'var(--gold-text)']
const DASHES = ['', '6 4', '2 3', '10 4 2 4', '']

/** What shows while a chart's code loads: the shape of a chart, shimmering, with the words for a screen reader. */
function ChartFallback() {
  return <div className="chart__fallback" role="status"><span className="visually-hidden">Loading chart</span><span className="skeleton" aria-hidden="true" /></div>
}

/** The treemap is its own chunk: it pulls in d3-hierarchy only when someone chooses it (ADR-013). */
const TreemapChart = lazy(() => import('./TreemapChart'))

const SankeyChart = lazy(() => import('./SankeyChart'))

const ScatterChart = lazy(() => import('./ScatterChart'))
const BulletChart = lazy(() => import('./BulletChart'))
const SlopeChart = lazy(() => import('./SlopeChart'))
const MultiplesChart = lazy(() => import('./MultiplesChart'))
const RadarChart = lazy(() => import('./RadarChart'))
const CalendarChart = lazy(() => import('./CalendarChart'))
const FormChart = lazy(() => import('./FormChart'))

const known = (t: string): t is ChartKind => Object.hasOwn(KIND_LABEL, t)
const PLOT_KINDS: readonly ChartKind[] = ['LINE', 'AREA', 'BAR', 'STACKED_BAR', 'STACKED_AREA']

/**
 * A chart drawn as plain SVG (no chart library: see ADR-012). A missing value is a gap in a line and no bar, never zero. The SVG is hidden from
 * assistive technology and replaced by a written summary plus a data table, so the same numbers are available without seeing the picture.
 */
export function ChartWidget({ chart, headingLevel = 3, asOfUtc, expanded = false, chartId }: { chartId?: string; chart: ChartWidgetData; headingLevel?: 2 | 3; asOfUtc?: string; expanded?: boolean }) {
  const id = useId()
  const figureRef = useRef<HTMLElement>(null)
  const [full, setFull] = useState(false)
  const [flat, toggleFlat] = useFlat()
  const rawSeries = toSeries(chart)
  const source = known(chart.widgetType) ? chart.widgetType : 'LINE'
  const caps = filterCapabilities(source, rawSeries)
  // Choices last for the visit; with Remember on they are kept per person (ui.views), under this page and the chart's id (its own, else its title).
  const { pathname } = useLocation()
  const prefs = useViewPrefs()
  const saveKey = viewKey(pathname, chartId ?? chart.title)
  const saved = readViewPrefs(prefs.preferences, saveKey, caps, { seriesIds: rawSeries.map((s) => s.id), views: [] })
  const remembered = hasViewPrefs(prefs.preferences, saveKey)
  const [local, setLocal] = useState<ViewFilters | null>(null)
  const viewFilters = local ?? saved ?? {}
  const setViewFilters = (next: ViewFilters) => { setLocal(next); if (remembered) prefs.save(saveKey, next) }
  const filtered = applyFilters(rawSeries, viewFilters, caps)
  const fullSeries = filtered.series
  const [range, setRange] = useState<ZoomRange | null>(null)
  const zooms = zoomChoices(fullSeries)
  const fullLength = categories(fullSeries).length
  const lastN = (z: number): ZoomRange => ({ from: fullLength - z, to: fullLength - 1 })
  const sameRange = (a: ZoomRange | null, b: ZoomRange) => a !== null && a.from === b.from && a.to === b.to
  const series = zoomRange(fullSeries, zooms.length > 0 ? range : null)
  const [hiddenRaw, setHidden] = useState<ReadonlySet<string>>(new Set())
  const hidden = reconcileHidden(hiddenRaw, series.map((s) => s.id))
  const [view, setView] = useState<ChartKind | null>(null)
  const options = compatibleKinds(source, series)
  const kind = view && options.includes(view) ? view : source
  const unit = series[0]?.unit ?? 'COUNT'
  const visible = series.filter((s) => !hidden.has(s.id))
  // The special forms have their own rules, in words only; the picture forms bring their own Show me.
  const insights = !isForm(kind) ? chartInsights(kind, visible) : isPictureForm(kind) ? [] : formInsights(kind, series)
  // A stack plan or room board viewed as a building is read through the building's own mapping.
  const drawn = kind === 'BUILDING' && !isPictureForm(source) ? asBuilding(series) : series
  // A Show Me step belongs to the chart as drawn: changing the view, range or visible series clears it.
  const ctx = `${JSON.stringify(viewFilters)}|${kind}|${range?.from ?? ''}-${range?.to ?? ''}|${[...hidden].sort().join(',')}`
  const [step, setStep] = useState<{ ctx: string; i: number } | null>(null)
  const spot = step && step.ctx === ctx && step.i < insights.length ? step.i : null
  const marks: readonly Mark[] = spot === null ? [] : insights[spot].marks
  const panel = (fallback?: string) => (
    <InsightPanel insights={insights} spot={spot} fallback={fallback} detail={spot === null || isForm(kind) ? null : <InsightDetail insight={insights[spot]} series={visible} title={chart.title} metricCode={chart.metricCode} inDialog={expanded} />} dig={dig} about={chart.title}
      onShow={() => setStep({ ctx, i: 0 })} onNext={() => setStep({ ctx, i: spot === null ? 0 : (spot + 1) % insights.length })} onClear={() => setStep(null)} />
  )
  const empty = !series.some((s) => s.points.some((p) => typeof p.y === 'number'))
  const Heading = `h${headingLevel}` as 'h2' | 'h3'
  const summary = `${isForm(kind) ? formSummary(kind, chart.title, drawn) : textAlternative(kind, chart.title, series)} ${filtered.notes.join(' ')}`
  const table = isForm(kind) ? formTable(kind, drawn) : undefined
  const drill = drillTargets(series)
  const { filters, selection, setSelection } = useWorkspace()
  const focus = (route: string) => {
    const id = propertyIdFromRoute(route)
    const property = id ? filters?.properties.find((p) => p.propertyId.toLowerCase() === id) : undefined
    return property && selection ? () => setSelection({ ...selection, propertyId: property.propertyId, regionId: property.regionId }) : null
  }
  // Comments belong to one property's chart: a portfolio figure depends on who is looking, so it takes none.
  const propertyId = propertyIdFromRoute(pathname) ?? selection?.propertyId
  const chartKey = chartId ?? chart.title
  const digIn = useDigIn()
  const place = { regionId: selection?.regionId, propertyId: propertyId ?? undefined }
  const dig = digIn(chart.metricCode, place)
  const marked = useQuery({ queryKey: ['thread-marks', propertyId], queryFn: ({ signal }) => listThreadMarks(propertyId!, signal), enabled: !!propertyId && !!filters })
  const notes = notesFor(chartKey, marked.data?.data ?? [])
  return (
    <ChartNotedContext value={notes}>
    <figure ref={figureRef} className={`chart${expanded ? ' chart--expanded' : ''}${flat ? '' : ' chart--depth'}`} data-spot={marks.length > 0 ? 'true' : 'false'} aria-labelledby={`${id}-t`} aria-describedby={`${id}-d`}>
      <div className="chart__head">
        <Heading id={`${id}-t`} className="chart__title">{chart.title}</Heading>
        <ChartDepth metricCode={chart.metricCode} />
        {dig && <Link className="chip chip--dig" to={dig}><Telescope aria-hidden="true" focusable="false" className="btn__icon" />Break Down<span className="visually-hidden"> {chart.title}</span></Link>}
        {!empty && <button type="button" className="chip" aria-pressed={flat} onClick={toggleFlat}><Layers aria-hidden="true" focusable="false" className="btn__icon" />Flat view</button>}
        {!empty && <ChartMenu title={chart.title} figure={figureRef} series={series} table={table} onExpand={expanded ? undefined : () => setFull(true)} />}
      </div>
      {full && <Dialog title={chart.title} subtext="The same chart, larger. Press Escape to close." icon={ChartColumn} onClose={() => setFull(false)}><ChartWidget chart={chart} headingLevel={3} asOfUtc={asOfUtc} expanded /></Dialog>}
      {chart.description && <p className="muted">{chart.description}</p>}
      <p id={`${id}-d`} className="visually-hidden">{summary}</p>
      {empty ? (
        <p className="chart__empty">{chart.emptyMessage ?? 'No values to chart for this selection.'}</p>
      ) : (
        <>
          {(caps.orders.length > 0 || caps.top.length > 0 || caps.hideEmpty || !isDefaultFilters(viewFilters)) && <ChartFilterBar title={chart.title} caps={caps} filters={viewFilters} onChange={setViewFilters} notes={filtered.notes} remember={prefs.canRemember ? { on: remembered, set: (on) => prefs.save(saveKey, on ? viewFilters : null) } : undefined} />}
          {options.length > 1 && (
            <div className="chart__views" role="group" aria-label={`Show ${chart.title} as`}>
              {options.map((k, n) => <button key={k} type="button" style={{ ['--i' as string]: n }} className="chip" aria-pressed={k === kind} onClick={() => setView(k === source ? null : k)}>{createElement(KIND_ICONS[k], { 'aria-hidden': true, focusable: 'false', className: 'btn__icon' })}{KIND_LABEL[k]}</button>)}
            </div>
          )}
          {zooms.length > 0 && PLOT_KINDS.includes(kind) && (
            <div className="chart__views" role="group" aria-label={`Time range for ${chart.title}`}>
              <button type="button" style={{ ['--i' as string]: 0 }} className="chip" aria-pressed={range === null} onClick={() => setRange(null)}><CalendarRange aria-hidden="true" focusable="false" className="btn__icon" />All</button>
              {zooms.map((z, n) => <button key={z} type="button" style={{ ['--i' as string]: n + 1 }} className="chip" aria-pressed={sameRange(range, lastN(z))} onClick={() => setRange(lastN(z))}><History aria-hidden="true" focusable="false" className="btn__icon" />Last {z}</button>)}
              <span className="muted">or drag across the chart to zoom</span>
            </div>
          )}
          {series.length > 1 && PLOT_KINDS.includes(kind) && (
            <ul className="chart__legend">
              {series.map((s, i) => (
                <li key={s.id}>
                  <button type="button" className="chart__toggle" aria-pressed={!hidden.has(s.id)} onClick={(e) => setHidden(e.shiftKey ? soloSeries(hidden, s.id, series.map((x) => x.id)) : toggleSeries(hidden, s.id, series.map((x) => x.id)))}>
                    <svg width="28" height="10" aria-hidden="true"><line x1="0" y1="5" x2="28" y2="5" stroke={COLOURS[i % 5]} strokeWidth="3" strokeDasharray={DASHES[i % 5]} /></svg> {s.name}
                    <span className="visually-hidden">{hidden.has(s.id) ? ', hidden. Press to show.' : ', shown. Press to hide.'}</span>
                  </button>
                </li>
              ))}
            </ul>
          )}
          {series.length > 1 && PLOT_KINDS.includes(kind) && <p className="muted chart__tip">Shift-click a name to show only that series; click it again to bring the rest back.</p>}
          {isForm(kind) ? <Suspense fallback={<ChartFallback />}><FormChart kind={kind} series={drawn} title={chart.title} asOfUtc={asOfUtc} id={chartKey} /></Suspense>
            : kind === 'FUNNEL' ? <Funnel series={series[0]} unit={unit} marks={marks} />
            : kind === 'HBAR' ? <HBars series={series[0]} unit={unit} marks={marks} />
            : kind === 'DONUT' ? <Donut series={series[0]} unit={unit} marks={marks} />
            : kind === 'TREEMAP' ? <Suspense fallback={<ChartFallback />}><TreemapChart series={series[0]} unit={unit} marks={marks} /></Suspense>
            : kind === 'SANKEY' ? <Suspense fallback={<ChartFallback />}><SankeyChart series={series} unit={unit} marks={marks} /></Suspense>
            : kind === 'SCATTER' ? <Suspense fallback={<ChartFallback />}><ScatterChart series={series[0]} unit={unit} marks={marks} xLabel={chart.xAxisLabel} yLabel={chart.yAxisLabel} /></Suspense>
            : kind === 'BULLET' ? <Suspense fallback={<ChartFallback />}><BulletChart series={series[0]} unit={unit} marks={marks} /></Suspense>
            : kind === 'SLOPE' ? <Suspense fallback={<ChartFallback />}><SlopeChart series={series} marks={marks} /></Suspense>
            : kind === 'MULTIPLES' ? <Suspense fallback={<ChartFallback />}><MultiplesChart series={series} marks={marks} /></Suspense>
            : kind === 'RADAR' ? <Suspense fallback={<ChartFallback />}><RadarChart series={series} unit={unit} marks={marks} /></Suspense>
            : kind === 'CALENDAR' ? <Suspense fallback={<ChartFallback />}><CalendarChart series={series[0]} marks={marks} /></Suspense>
            : kind === 'HEATMAP' ? <Heat series={series} marks={marks} />
            : <Plot kind={kind as PlotKind} series={series} hidden={hidden} marks={marks} hint={panel('Point at, tap or arrow through the chart to read a value.')} asOf={asOfUtc ? formatDate(asOfUtc) : undefined} unit={unit} yLabel={chart.yAxisLabel} xLabel={chart.xAxisLabel} digMonth={dig ? (month) => (monthRange(month) ? digIn(chart.metricCode, { ...place, month }) : null) : undefined} onBrush={zooms.length > 0 ? (a, b) => { const r = brushRange(range, a, b, fullLength); if (r) setRange(r) } : undefined} />}
          {!PLOT_KINDS.includes(kind) && insights.length > 0 && <div className="chart__readout chart__readout--insight">{panel()}</div>}
          {drill.length > 0 && (
            <details className="chart__drill">
              <summary><Building2 aria-hidden="true" focusable="false" className="btn__icon" />Properties in this chart ({drill.length})</summary>
              <ul aria-label={`Properties in ${chart.title}`}>{drill.map((d) => {
                const f = focus(d.route)
                const id = propertyIdFromRoute(d.route)
                const there = id ? digIn(chart.metricCode, { propertyId: id }) : null
                return (
                  <li key={d.route} className="chart__drill-item">
                    <Link to={d.route} className="chart__drill-link">{d.label}</Link>
                    {f && <button type="button" className="chart__drill-act" onClick={f} title="Filter this page"><FunnelIcon aria-hidden="true" focusable="false" /><span className="visually-hidden">Filter page to {d.label}</span></button>}
                    {there && <Link to={there} className="chart__drill-act chart__drill-act--dig" title="Break Down"><Telescope aria-hidden="true" focusable="false" /><span className="visually-hidden">Break Down {d.label}</span></Link>}
                  </li>
                )
              })}</ul>
            </details>
          )}
          {propertyId && filters && <ChartNotes title={chart.title} chartKey={chartKey} propertyId={propertyId} series={series} notes={notes} />}
          <ChartFindings metricCode={chart.metricCode} />
          <ChartRecommendations metricCode={chart.metricCode} />
          <details className="chart__data">
            <summary>View as a table</summary>
            {table ? <FormGrid {...table} /> : <DataGrid series={series} />}
          </details>
        </>
      )}
    </figure>
    </ChartNotedContext>
  )
}

function Plot({ kind, series: all, hidden, asOf, unit, yLabel, xLabel, onBrush, marks, hint, digMonth }: { digMonth?: (month: string) => string | null; marks: readonly Mark[]; hint: ReactNode; onBrush?: (from: number, to: number) => void; kind: PlotKind; series: ChartSeriesInput[]; hidden: ReadonlySet<string>; asOf?: string; unit: string; yLabel?: string; xLabel?: string }) {
  const cats = categories(all)
  const series = all.filter((s) => !hidden.has(s.id))
  const gid = useId().replace(/:/g, '')
  const [hover, setHover] = useState<number | null>(null)
  const [dragFrom, setDragFrom] = useState<number | null>(null)
  const [pinned, setPinned] = useState<number | null>(null)
  const [announce, setAnnounce] = useState('')
  const { link, hover: linkHover, pin: linkPin, clear: linkClear } = useChartLink()
  const pick = useChartPick()
  const bars = kind === 'BAR' || kind === 'STACKED_BAR'
  const stackedArea = kind === 'STACKED_AREA'
  const drawn = stackedArea ? cumulativeSeries(series, cats) : series
  const scaleSeries = kind === 'STACKED_BAR' ? stackedSeriesForScale(series, cats) : drawn
  // A rotated y-axis title needs its own column left of the tick values, or the two overlap.
  const left = yLabel ? BOX.left + 26 : BOX.left
  const endLabelled = !bars && series.length > 1 && series.length <= 5
  const rightPad = endLabelled ? 88 : BOX.right
  const ci = (id: string) => Math.max(0, all.findIndex((a) => a.id === id))
  const slot = (BOX.width - left - rightPad) / Math.max(1, bars ? cats.length : cats.length - 1)
  const label = (c: string | number) => all.flatMap((s) => s.points).find((p) => p.x === c)?.label ?? String(c)
  const tick = tickLayout(cats.map(label), slot)
  const box: Box = { ...BOX, left, right: rightPad, bottom: tick.twoLines ? 54 : BOX.bottom }
  const band = (box.width - box.left - box.right) / Math.max(1, cats.length)
  const y = yScale(scaleSeries, box, bars || kind === 'AREA' || stackedArea)
  const xs = bars ? null : xPositions(cats.length, box)
  const baseline = y.at(Math.max(0, y.min))
  const barList = kind === 'STACKED_BAR' ? stackedBars(series, cats, box, y) : kind === 'BAR' ? groupedBars(series, cats, box, y) : []
  const centres = xs ?? cats.map((_, i) => box.left + band * (i + 0.5))
  const labels = cats.map(label)
  const linked = linkedIndex(link, labels)
  const active = hover ?? pinned ?? linked
  const hoverAt = (i: number | null) => { setHover(i); linkHover(i === null ? null : labels[i]) }
  const pinAt = (next: number | null) => { setPinned(next); if (next === null) linkClear(); else if (!(link.pinned && sameLabel(link.label, labels[next]))) linkPin(labels[next]) }
  const hasTarget = !stackedArea && kind !== 'STACKED_BAR' && series.some((s) => cats.some((c) => targetAt(s, c) !== null))
  const ends = endLabelled ? endLabels(drawn.map((s) => { const last = [...cats].reverse().map((c) => valueAt(s, c)).find((v) => v !== null) ?? null; return { id: s.id, name: s.name, y: last === null ? null : y.at(last) } }), box.top + 6, H - box.bottom) : []
  const flags = !bars && !stackedArea && series.length === 1 ? extremes(drawn[0]) : null
  const noted = useChartNoted()
  const spotted = marks.length > 0 ? cats.map((c, i) => (isMarked(marks, label(c)) ? i : -1)).filter((i) => i >= 0) : []
  const readout = active === null ? null : readoutAt(all, cats, active, hidden, asOf, hover !== null && pinned !== null ? pinned : null)
  const indexAt = (e: PointerEvent<HTMLDivElement> | ReactMouseEvent<HTMLDivElement>) => {
    const r = e.currentTarget.getBoundingClientRect()
    const x = toViewX(e.clientX, r.left, r.width, W)
    if (bars) return bandIndex(x, box, cats.length)
    // Nearest-point snapping must stop at the edge of the plot, or the axis labels and margins keep a point lit (columns already do).
    const vy = ((e.clientY - r.top) / Math.max(1, r.height)) * H
    const slack = 10
    if (x < box.left - slack || x > W - box.right + slack || vy < box.top - slack || vy > H - box.bottom + slack) return null
    return nearestIndex(x, centres)
  }
  /** The end of a drag counts wherever the finger or mouse drifted to, so a range is not lost by straying off the plot. */
  const dragIndexAt = (e: PointerEvent<HTMLDivElement>) => {
    const r = e.currentTarget.getBoundingClientRect()
    const x = toViewX(e.clientX, r.left, r.width, W)
    return bars ? bandIndex(Math.min(Math.max(x, box.left), W - box.right - 1), box, cats.length) : nearestIndex(x, centres)
  }
  const announceAt = (i: number | null) => setAnnounce(i === null ? '' : readoutAt(all, cats, i, hidden, asOf)?.text ?? '')
  const onKey = (e: KeyboardEvent<HTMLDivElement>) => {
    if (e.key === 'Escape') { hoverAt(null); pinAt(null); setAnnounce(''); return }
    if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); const next = pinNext(pinned, hover ?? pinned); pinAt(next); if (pick && next !== null) pick(labels[next]!); return }
    const next = stepIndex(active, e.key, cats.length)
    if (next === null) return
    e.preventDefault()
    hoverAt(next)
    announceAt(next)
  }
  return (
    <>
    <div
      className="chart__plot"
      tabIndex={0}
      role="application"
      aria-label={`Interactive chart. ${cats.length} points. Use the arrow keys to read each point, Enter to keep one, Escape to clear.`}
      onPointerMove={(e) => { if (e.pointerType !== 'touch' || dragFrom !== null) hoverAt(indexAt(e) ?? (dragFrom !== null ? dragIndexAt(e) : null)) }}
      onPointerLeave={() => hoverAt(null)}
      onPointerDown={(e) => { const at = indexAt(e); if (onBrush) setDragFrom(at); const next = pinNext(pinned, at); pinAt(next); if (e.pointerType === 'touch') hoverAt(null); announceAt(next) }}
      onPointerUp={(e) => { if (dragFrom !== null && onBrush) { const to = dragIndexAt(e); if (to !== null && Math.abs(to - dragFrom) >= 2) { setPinned(null); onBrush(dragFrom, to) } } setDragFrom(null); if (e.pointerType === 'touch') hoverAt(null) }}
      onPointerCancel={() => { setDragFrom(null); hoverAt(null) }}
      onClick={pick ? (e) => { const at = indexAt(e); if (at !== null) pick(labels[at]!) } : undefined}
      onKeyDown={onKey}
      onBlur={() => hoverAt(null)}
    >
    <svg className="chart__svg" viewBox={`0 0 ${W} ${H}`} role="img" aria-hidden="true" focusable="false">
      <defs>
        <pattern id={`${gid}hatch`} width="6" height="6" patternUnits="userSpaceOnUse" patternTransform="rotate(45)"><line x1="0" y1="0" x2="0" y2="6" stroke="var(--bg)" strokeWidth="2" strokeOpacity="0.55" /></pattern>
        {COLOURS.map((c, i) => (
          <g key={i}>
            <linearGradient id={`${gid}b${i}`} x1="0" y1="0" x2="0" y2="1"><stop offset="0%" stopColor={c} stopOpacity="1" /><stop offset="100%" stopColor={c} stopOpacity="0.62" /></linearGradient>
            <linearGradient id={`${gid}a${i}`} x1="0" y1="0" x2="0" y2="1"><stop offset="0%" stopColor={c} stopOpacity="0.4" /><stop offset="100%" stopColor={c} stopOpacity="0.02" /></linearGradient>
          </g>
        ))}
      </defs>
      {y.ticks.map((t) => (
        <g key={t}>
          <line x1={box.left} x2={W - box.right} y1={y.at(t)} y2={y.at(t)} className="chart__grid" />
          <text x={box.left - 6} y={y.at(t)} textAnchor="end" dominantBaseline="middle" className="chart__tick">{formatValue(t, unit, { compact: true })}</text>
        </g>
      ))}
      {cats.map((c, i) => i % tick.stride === 0 && (
        <text key={String(c)} x={xs ? xs[i] : box.left + band * (i + 0.5)} y={H - box.bottom + 16} textAnchor="middle" className="chart__tick">
          <title>{label(c)}</title>
          {tick.lines[i].map((l, k) => <tspan key={k} x={xs ? xs[i] : box.left + band * (i + 0.5)} dy={k === 0 ? 0 : 13}>{l}</tspan>)}
        </text>
      ))}
      {yLabel && <text x={12} y={(box.top + H - box.bottom) / 2} className="chart__axis" transform={`rotate(-90 12 ${(box.top + H - box.bottom) / 2})`} textAnchor="middle" dy="0" >{yLabel}</text>}
      {xLabel && <text x={(box.left + W - box.right) / 2} y={H - 2} textAnchor="middle" className="chart__axis">{xLabel}</text>}
      {dragFrom !== null && hover !== null && hover !== dragFrom && <rect x={Math.min(centres[dragFrom], centres[hover])} y={box.top} width={Math.abs(centres[hover] - centres[dragFrom])} height={H - box.top - box.bottom} className="chart__band" />}
      {active !== null && (bars
        ? <rect x={box.left + band * active} y={box.top} width={band} height={H - box.top - box.bottom} className="chart__band" />
        : <line x1={centres[active]} x2={centres[active]} y1={box.top} y2={H - box.bottom} className="chart__crosshair" />)}
      {spotted.map((i) => (bars
        ? <rect key={`sp${i}`} x={box.left + band * i} y={box.top} width={band} height={H - box.top - box.bottom} className="chart__spot-band" />
        : <line key={`sp${i}`} x1={centres[i]} x2={centres[i]} y1={box.top} y2={H - box.bottom} className="chart__spot-line" />))}
      {barList.map((b, i) => <rect key={i} x={b.x} y={b.y} width={b.width} height={b.height} rx="3" fill={`url(#${gid}b${ci(series[b.series]?.id ?? '') % 5})`} stroke="var(--bg)" strokeWidth="1" style={{ animationDelay: `${Math.min(b.category, 14) * 35}ms` }} className={`chart__bar${b.category === active ? ' is-hot' : ''}`} />)}
      {barList.filter((b) => b.category === active && b.height > 4).map((b, i) => { const d = Math.min(7, b.width * 0.22); const f = `url(#${gid}b${ci(series[b.series]?.id ?? '') % 5})`; return <g key={`x${i}`} pointerEvents="none" className="chart__face"><polygon points={`${b.x},${b.y} ${b.x + d},${b.y - d} ${b.x + b.width + d},${b.y - d} ${b.x + b.width},${b.y}`} fill={f} className="chart__face-top" /><polygon points={`${b.x + b.width},${b.y} ${b.x + b.width + d},${b.y - d} ${b.x + b.width + d},${b.y + b.height - d} ${b.x + b.width},${b.y + b.height}`} fill={f} className="chart__face-side" /></g> })}
      {barList.filter((b) => [2, 3].includes(ci(series[b.series]?.id ?? '') % 5)).map((b, i) => <rect key={`h${i}`} x={b.x} y={b.y} width={b.width} height={b.height} rx="3" fill={`url(#${gid}hatch)`} pointerEvents="none" />)}
      <g key={kind} className="chart__reveal">
      {xs && stackedArea && [...drawn].reverse().map((s) => {
        return <g key={`fill-${s.id}`}>{segments(cats.map((c) => valueAt(s, c)), xs, y.at).map((g, i) => <path key={i} d={areaPath(g, baseline)} fill={`url(#${gid}a${ci(s.id) % 5})`} stroke="none" />)}</g>
      })}
      {xs && drawn.map((s, si) => {
        const segs = segments(cats.map((c) => valueAt(s, c)), xs, y.at)
        return (
          <g key={s.id} stroke={COLOURS[ci(s.id) % 5]} fill="none">
            {kind === 'AREA' && si === 0 && segs.map((g, i) => <path key={`a${i}`} d={areaPath(g, baseline)} fill={`url(#${gid}a0)`} stroke="none" />)}
            {segs.map((g, i) => <path key={i} d={linePath(g)} strokeWidth="2.5" strokeDasharray={DASHES[ci(s.id) % 5]} strokeLinejoin="round" strokeLinecap="round" />)}
            {segs.flatMap((g) => g.points).map((p, i) => <circle key={i} cx={p.x} cy={p.y} r="3" fill="var(--bg)" strokeWidth="2" />)}
          </g>
        )
      })}
      </g>
      {hasTarget && !bars && xs && drawn.map((s) => segments(cats.map((c) => targetAt(s, c)), xs, y.at).map((g, i) => <path key={`t${s.id}${i}`} d={linePath(g)} fill="none" stroke={COLOURS[ci(s.id) % 5]} className="chart__target" strokeWidth="2" strokeDasharray="1 6" strokeLinecap="round" />))}
      {hasTarget && bars && barList.map((b, i) => { const t = targetAt(drawn[b.series], cats[b.category]); return t === null ? null : <line key={`tb${i}`} x1={b.x - 2} x2={b.x + b.width + 2} y1={y.at(t)} y2={y.at(t)} className="chart__target chart__target--tick" stroke="var(--text)" strokeWidth="2.5" strokeLinecap="round" /> })}
      {ends.map((l) => <g key={`end${l.id}`} className="chart__end"><line x1={W - box.right + 3} x2={W - box.right + 13} y1={l.y} y2={l.y} stroke={COLOURS[ci(l.id) % 5]} strokeWidth="3" strokeDasharray={DASHES[ci(l.id) % 5]} /><text x={W - box.right + 17} y={l.y} dominantBaseline="middle" className="chart__endlabel">{l.text}</text></g>)}
      {flags && ([['Peak', flags.peak, true], ['Low', flags.low, false]] as const).map(([name, e, up]) => {
        const py = y.at(e.value)
        const below = !up && py + 18 < H - box.bottom
        return <text key={name} x={centres[e.index]} y={below ? py + 18 : py - 10} textAnchor={e.index < 2 ? 'start' : e.index > cats.length - 3 ? 'end' : 'middle'} className="chart__flag">{name} {formatValue(e.value, unit, { compact: true })}</text>
      })}
      {!bars && !stackedArea && spotted.length > 0 && drawn.map((s) => spotted.map((i) => {
        const v = valueAt(s, cats[i])
        return v === null || !isMarked(marks, label(cats[i]), s.id) ? null : <circle key={`${s.id}${i}`} cx={centres[i]} cy={y.at(v)} r="9" fill="none" stroke={COLOURS[ci(s.id) % 5]} strokeWidth="3" className="chart__spot-ring" />
      }))}
      {cats.flatMap((c, i) => drawn.map((s) => {
        const v = valueAt(s, c)
        return v === null || noted.length === 0 || !isMarked(noted, label(c), s.id) ? null : <circle key={`n${s.id}${i}`} cx={centres[i]} cy={y.at(v) - 10} r="4" className="chart__note-dot" />
      }))}
      {bars && spotted.length > 0 && barList.filter((b) => spotted.includes(b.category) && isMarked(marks, label(cats[b.category]), drawn[b.series]?.id)).map((b, i) => <rect key={`sb${i}`} x={b.x - 2} y={b.y - 2} width={b.width + 4} height={b.height + 4} fill="none" className="chart__spot-ring" strokeWidth="3" stroke="var(--text)" />)}
      {active !== null && !bars && drawn.map((s) => {
        const v = valueAt(s, cats[active])
        return v === null ? null : <circle key={s.id} cx={centres[active]} cy={y.at(v)} r="6" fill="var(--bg)" stroke={COLOURS[ci(s.id) % 5]} strokeWidth="3" className="chart__focus-dot" />
      })}
    </svg>
    </div>
    <div className="chart__readout" data-active={readout ? 'true' : 'false'}>
      {readout ? (
        <>
          <strong>{readout.title}</strong>
          <ul>{readout.rows.map((r) => <li key={r.seriesId}><span>{r.name}</span> <strong>{r.value}</strong>{r.target && <span className="muted"> target {r.target}</span>}{r.delta && <span className="chart__delta"> {r.delta} from {readout.compareTitle}</span>}</li>)}</ul>
          {readout.asOf && <span className="muted">As of {readout.asOf}</span>}
          {pinned !== null && <span className="muted"> Kept. Tap the same point to clear.</span>}
          {pinned !== null && digMonth?.(String(cats[pinned])) && <Link className="chip chip--dig chart__dig" to={digMonth(String(cats[pinned]))!}><Telescope aria-hidden="true" focusable="false" className="btn__icon" />Break Down {labels[pinned]}</Link>}
        </>
      ) : hint}
    </div>
    <p className="visually-hidden" aria-live="polite" role="status">{announce}</p>
    </>
  )
}

function Funnel({ series, unit, marks }: { series: ChartSeriesInput | undefined; unit: string; marks: readonly Mark[] }) {
  const steps = funnelSteps(series)
  const h = useHighlight(marks)
  return (
    <ol className="funnel">
      {steps.map((s, i) => (
        <li key={i} className={h.cls('funnel__step', s.label)} style={{ ['--i' as string]: i }} {...h.on(s.label)}>
          <span className="funnel__label">{s.label}</span>
          <span className="funnel__track" aria-hidden="true"><span className="funnel__bar" style={{ width: `${s.width * 100}%` }} /></span>
          <span className="funnel__value">
            {s.value === null ? NOT_AVAILABLE : formatValue(s.value, unit)}
            {s.share !== null && <span className="muted"> ({formatValue(s.share, 'PERCENT')} of previous)</span>}
          </span>
        </li>
      ))}
    </ol>
  )
}

/** Class list for a drawn item: `spot-able` so it dims while something is being shown, `is-spot` when it is one of the marks. */
function spotClass(base: string, marks: readonly Mark[], label: string, seriesId?: string): string {
  return `${base} spot-able${marks.length > 0 && isMarked(marks, label, seriesId) ? ' is-spot' : ''}`
}

function FormGrid({ head, rows }: FormTable) {
  return (
    <TableWrap>
      <table className="table">
        <thead><tr>{head.map((h, i) => <th key={i} scope="col">{h}</th>)}</tr></thead>
        <tbody>{rows.map((r, i) => <tr key={i}>{r.map((c, j) => (j === 0 ? <th key={j} scope="row">{c}</th> : <td key={j}>{c}</td>))}</tr>)}</tbody>
      </table>
    </TableWrap>
  )
}

function DataGrid({ series }: { series: ChartSeriesInput[] }) {
  const cats = categories(series)
  return (
    <TableWrap>
      <table className="table">
        <thead>
          <tr><th scope="col">Period</th>{series.map((s) => <th key={s.id} scope="col" className="num">{s.name}</th>)}</tr>
        </thead>
        <tbody>
          {cats.map((c) => (
            <tr key={String(c)}>
              <th scope="row">{series.flatMap((s) => s.points).find((p) => p.x === c)?.label ?? String(c)}</th>
              {series.map((s) => <td key={s.id} className="num">{formatValue(valueAt(s, c), s.unit ?? 'COUNT')}</td>)}
            </tr>
          ))}
        </tbody>
      </table>
    </TableWrap>
  )
}

/** Horizontal bars as rows (label, bar, value): they read well on a phone and scale to long labels. Not a plot, so the text is real text. */
function HBars({ series, unit, marks }: { series: ChartSeriesInput | undefined; unit: string; marks: readonly Mark[] }) {
  const rows = hbarRows(series)
  const h = useHighlight(marks)
  return (
    <ul className="hbars">
      {rows.map((r, i) => (
        <li key={i} className={h.cls('hbars__row', r.label)} style={{ ['--i' as string]: i }} {...h.on(r.label)}>
          <span className="hbars__label">{r.label}</span>
          <span className="hbars__track" aria-hidden="true"><span className="hbars__bar" style={{ width: `${r.width * 100}%` }} /></span>
          <span className="hbars__value">{r.value === null ? NOT_AVAILABLE : formatValue(r.value, unit)}</span>
        </li>
      ))}
    </ul>
  )
}

/**
 * A donut of shares. Slices sweep in, lift out with a shadow when pointed at or tapped, and the centre names the slice (otherwise the total). The legend carries every
 * value and share as text, lights up with its slice, and each slice has a swatch plus a pattern so colour is not the only cue.
 */
function Donut({ series, unit, marks }: { series: ChartSeriesInput | undefined; unit: string; marks: readonly Mark[] }) {
  const slices = donutSlices(series, 110, 110, 100, 62)
  const total = slices.reduce((a, s) => a + s.value, 0)
  const { link, hover } = useChartLink()
  const pick = useChartPick()
  const [hotRaw, setHotRaw] = useState<number | null>(null)
  const setHot = (i: number | null) => { setHotRaw(i); hover(i === null ? null : slices[i]?.label ?? null) }
  const linkedAt = link.label ? slices.findIndex((x) => sameLabel(x.label, link.label)) : -1
  const hot = hotRaw ?? (linkedAt >= 0 ? linkedAt : null)
  const mids = slices.map((_, i) => (slices.slice(0, i).reduce((a, x) => a + x.share, 0) + slices[i].share / 2) * Math.PI * 2)
  const h = hot === null ? null : slices[hot]
  const short = (t: string) => (t.length > 15 ? `${t.slice(0, 14)}…` : t)
  return (
    <div className="donut">
      <svg viewBox="-12 -12 244 244" className="donut__svg" aria-hidden="true" focusable="false">
        {slices.map((sl, i) => {
          const lift = hot === i || (marks.length > 0 && isMarked(marks, sl.label))
          return (
            <g key={sl.index} className="donut__enter" style={{ animationDelay: `${i * 90}ms` }}>
              <path
                d={sl.path}
                fill={COLOURS[i % 5]}
                stroke="var(--bg)"
                strokeWidth="2"
                pointerEvents="none"
                className={spotClass(`donut__slice${hot === i ? ' is-hot' : ''}`, marks, sl.label)}
                style={{ transform: lift ? `translate(${(Math.sin(mids[i]) * 9).toFixed(1)}px, ${(-Math.cos(mids[i]) * 9).toFixed(1)}px)` : undefined }}
              />
              {/* The slice moves when lifted, so pointer events go to a copy that never moves: otherwise the pointer leaves the moved shape at its edge and the slice flickers. */}
              <path
                d={sl.path}
                fill="transparent"
                pointerEvents="all"
                className="donut__hit"
                onPointerEnter={(e) => { if (e.pointerType === 'mouse') setHot(i) }}
                onPointerLeave={(e) => { if (e.pointerType === 'mouse') setHot(null) }}
                onClick={() => { setHot(hotRaw === i ? null : i); pick?.(sl.label) }}
              />
            </g>
          )
        })}
        {h ? (
          <g className="donut__centre" pointerEvents="none">
            <text x="110" y="96" textAnchor="middle" className="chart__tick">{short(h.label)}</text>
            <text x="110" y="118" textAnchor="middle" className="donut__total">{formatValue(h.value, unit, { compact: true })}</text>
            <text x="110" y="136" textAnchor="middle" className="chart__tick">{formatValue(h.share, 'PERCENT')} of total</text>
          </g>
        ) : (
          <g pointerEvents="none">
            <text x="110" y="106" textAnchor="middle" className="donut__total">{formatValue(total, unit, { compact: true })}</text>
            <text x="110" y="126" textAnchor="middle" className="chart__tick">total</text>
          </g>
        )}
      </svg>
      <ul className="donut__legend">
        {slices.map((sl, i) => (
          <li key={sl.index} className={spotClass(`donut__item${hot === i ? ' is-hot' : ''}`, marks, sl.label)} onPointerEnter={(e) => { if (e.pointerType === 'mouse') setHot(i) }} onPointerLeave={(e) => { if (e.pointerType === 'mouse') setHot(null) }}>
            <svg width="28" height="10" aria-hidden="true"><line x1="0" y1="5" x2="28" y2="5" stroke={COLOURS[i % 5]} strokeWidth="3" strokeDasharray={DASHES[i % 5]} /></svg>
            <span>{sl.label}</span> <strong>{formatValue(sl.value, unit)}</strong> <span className="muted">({formatValue(sl.share, 'PERCENT')})</span>
          </li>
        ))}
      </ul>
    </div>
  )
}

/** A heat map: rows are series, columns are categories, each row graded on its own scale. Every cell prints its value; the small meter repeats the level without colour. */
function Heat({ series, marks }: { series: ChartSeriesInput[]; marks: readonly Mark[] }) {
  const grid = heatGrid(series)
  const h = useHighlight(marks)
  const label = (c: string | number) => series.flatMap((s) => s.points).find((p) => p.x === c)?.label ?? String(c)
  return (
    <div className="table-wrap">
      <table className="heat">
        <thead>
          <tr><th scope="col"><span className="visually-hidden">Series</span></th>{grid.cols.map((c) => <th key={String(c)} scope="col">{label(c)}</th>)}</tr>
        </thead>
        <tbody>
          {grid.rows.map((r) => (
            <tr key={r.id}>
              <th scope="row">{r.name}</th>
              {r.cells.map((c, i) => (
                <td key={i} className={h.cls(c.value === null ? 'heat__cell heat__cell--na' : 'heat__cell', label(grid.cols[i]), r.id)} data-col={label(grid.cols[i])} style={{ ['--level' as string]: c.level }} {...h.on(label(grid.cols[i]))}>
                  {formatValue(c.value, r.unit, { compact: true })}
                  {c.value !== null && <span className="heat__meter" aria-hidden="true" />}
                </td>
              ))}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  )
}
