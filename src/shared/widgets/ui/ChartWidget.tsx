/* The plot is a keyboard-operable explorer (role=application: arrow keys, Enter, Escape, with a live readout), which the two rules below do not model. */
/* oxlint-disable jsx-a11y/no-noninteractive-element-interactions, jsx-a11y/no-noninteractive-tabindex */
import { lazy, Suspense, useId, useState, type KeyboardEvent, type PointerEvent } from 'react'
import { areaPath, categories, drillTargets, propertyIdFromRoute, funnelSteps, groupedBars, labelStride, linePath, segments, stackedBars, stackedSeriesForScale, textAlternative, valueAt, xPositions, yScale, type Box, type ChartKind, type ChartSeriesInput, type PlotKind } from '../logic/chart'
import { compatibleKinds, cumulativeSeries, donutSlices, hbarRows, heatGrid, KIND_LABEL, brushRange, zoomChoices, zoomRange, type ZoomRange } from '../logic/chartViews'
import { formatDate, formatValue, NOT_AVAILABLE } from '../logic/format'
import { Link } from 'react-router'
import { useWorkspace } from '../../workspace/useWorkspace'
import type { ChartWidgetData } from '../../api/types'
import { toSeries } from '../logic/adapt'
import { bandIndex, nearestIndex, pinNext, readoutAt, reconcileHidden, stepIndex, toggleSeries, toViewX } from '../logic/chartInteraction'

const W = 640
const H = 280
const BOX: Box = { width: W, height: H, left: 52, right: 12, top: 12, bottom: 34 }
/** Series colours (theme tokens, each at least 3:1 on the page) plus a dash pattern, so series differ without colour. */
const COLOURS = ['var(--primary)', 'var(--teal)', 'var(--pink)', 'var(--plum)', 'var(--gold-text)']
const DASHES = ['', '6 4', '2 3', '10 4 2 4', '']

/** The treemap is its own chunk: it pulls in d3-hierarchy only when someone chooses it (ADR-013). */
const TreemapChart = lazy(() => import('./TreemapChart'))

const SankeyChart = lazy(() => import('./SankeyChart'))

const ScatterChart = lazy(() => import('./ScatterChart'))

const known = (t: string): t is ChartKind => ['LINE', 'AREA', 'BAR', 'STACKED_BAR', 'STACKED_AREA', 'FUNNEL', 'HBAR', 'DONUT', 'HEATMAP', 'TREEMAP', 'SANKEY', 'SCATTER'].includes(t)
const PLOT_KINDS: readonly ChartKind[] = ['LINE', 'AREA', 'BAR', 'STACKED_BAR', 'STACKED_AREA']

/**
 * A chart drawn as plain SVG (no chart library: see ADR-012). A missing value is a gap in a line and no bar, never zero. The SVG is hidden from
 * assistive technology and replaced by a written summary plus a data table, so the same numbers are available without seeing the picture.
 */
export function ChartWidget({ chart, headingLevel = 3, asOfUtc }: { chart: ChartWidgetData; headingLevel?: 2 | 3; asOfUtc?: string }) {
  const id = useId()
  const fullSeries = toSeries(chart)
  const [range, setRange] = useState<ZoomRange | null>(null)
  const zooms = zoomChoices(fullSeries)
  const fullLength = categories(fullSeries).length
  const lastN = (z: number): ZoomRange => ({ from: fullLength - z, to: fullLength - 1 })
  const sameRange = (a: ZoomRange | null, b: ZoomRange) => a !== null && a.from === b.from && a.to === b.to
  const series = zoomRange(fullSeries, zooms.length > 0 ? range : null)
  const [hiddenRaw, setHidden] = useState<ReadonlySet<string>>(new Set())
  const hidden = reconcileHidden(hiddenRaw, series.map((s) => s.id))
  const [view, setView] = useState<ChartKind | null>(null)
  const source = known(chart.widgetType) ? chart.widgetType : 'LINE'
  const options = compatibleKinds(source, series)
  const kind = view && options.includes(view) ? view : source
  const unit = series[0]?.unit ?? 'COUNT'
  const empty = !series.some((s) => s.points.some((p) => typeof p.y === 'number'))
  const Heading = `h${headingLevel}` as 'h2' | 'h3'
  const summary = textAlternative(kind, chart.title, series)
  const drill = drillTargets(series)
  const { filters, selection, setSelection } = useWorkspace()
  const focus = (route: string) => {
    const id = propertyIdFromRoute(route)
    const property = id ? filters?.properties.find((p) => p.propertyId.toLowerCase() === id) : undefined
    return property && selection ? () => setSelection({ ...selection, propertyId: property.propertyId, regionId: property.regionId }) : null
  }
  return (
    <figure className="chart" aria-labelledby={`${id}-t`} aria-describedby={`${id}-d`}>
      <Heading id={`${id}-t`} className="chart__title">{chart.title}</Heading>
      {chart.description && <p className="muted">{chart.description}</p>}
      <p id={`${id}-d`} className="visually-hidden">{summary}</p>
      {empty ? (
        <p className="chart__empty">{chart.emptyMessage ?? 'No values to chart for this selection.'}</p>
      ) : (
        <>
          {options.length > 1 && (
            <div className="chart__views" role="group" aria-label={`Show ${chart.title} as`}>
              {options.map((k) => <button key={k} type="button" className="chip" aria-pressed={k === kind} onClick={() => setView(k === source ? null : k)}>{KIND_LABEL[k]}</button>)}
            </div>
          )}
          {zooms.length > 0 && PLOT_KINDS.includes(kind) && (
            <div className="chart__views" role="group" aria-label={`Time range for ${chart.title}`}>
              <button type="button" className="chip" aria-pressed={range === null} onClick={() => setRange(null)}>All</button>
              {zooms.map((z) => <button key={z} type="button" className="chip" aria-pressed={sameRange(range, lastN(z))} onClick={() => setRange(lastN(z))}>Last {z}</button>)}
              <span className="muted">or drag across the chart to zoom</span>
            </div>
          )}
          {series.length > 1 && PLOT_KINDS.includes(kind) && (
            <ul className="chart__legend">
              {series.map((s, i) => (
                <li key={s.id}>
                  <button type="button" className="chart__toggle" aria-pressed={!hidden.has(s.id)} onClick={() => setHidden(toggleSeries(hidden, s.id, series.map((x) => x.id)))}>
                    <svg width="28" height="10" aria-hidden="true"><line x1="0" y1="5" x2="28" y2="5" stroke={COLOURS[i % 5]} strokeWidth="3" strokeDasharray={DASHES[i % 5]} /></svg> {s.name}
                    <span className="visually-hidden">{hidden.has(s.id) ? ', hidden. Press to show.' : ', shown. Press to hide.'}</span>
                  </button>
                </li>
              ))}
            </ul>
          )}
          {kind === 'FUNNEL' ? <Funnel series={series[0]} unit={unit} />
            : kind === 'HBAR' ? <HBars series={series[0]} unit={unit} />
            : kind === 'DONUT' ? <Donut series={series[0]} unit={unit} />
            : kind === 'TREEMAP' ? <Suspense fallback={<p className="muted">Loading treemap…</p>}><TreemapChart series={series[0]} unit={unit} /></Suspense>
            : kind === 'SANKEY' ? <Suspense fallback={<p className="muted">Loading flow diagram…</p>}><SankeyChart series={series} unit={unit} /></Suspense>
            : kind === 'SCATTER' ? <Suspense fallback={<p className="muted">Loading scatter plot…</p>}><ScatterChart series={series[0]} unit={unit} xLabel={chart.xAxisLabel} yLabel={chart.yAxisLabel} /></Suspense>
            : kind === 'HEATMAP' ? <Heat series={series} />
            : <Plot kind={kind as PlotKind} series={series} hidden={hidden} asOf={asOfUtc ? formatDate(asOfUtc) : undefined} unit={unit} yLabel={chart.yAxisLabel} xLabel={chart.xAxisLabel} onBrush={zooms.length > 0 ? (a, b) => { const r = brushRange(range, a, b, fullLength); if (r) setRange(r) } : undefined} />}
          {drill.length > 0 && (
            <nav className="chart__drill" aria-label={`Open detail for ${chart.title}`}>
              <span className="muted">Open a property, or filter this page to it:</span>
              <ul>{drill.map((d) => {
                const f = focus(d.route)
                return <li key={d.route} className="chart__drill-item"><Link to={d.route} className="chart__drill-link">{d.label}</Link>{f && <button type="button" className="chart__drill-filter" onClick={f}>Filter<span className="visually-hidden"> page to {d.label}</span></button>}</li>
              })}</ul>
            </nav>
          )}
          <details className="chart__data">
            <summary>View as a table</summary>
            <DataGrid series={series} />
          </details>
        </>
      )}
    </figure>
  )
}

function Plot({ kind, series: all, hidden, asOf, unit, yLabel, xLabel, onBrush }: { onBrush?: (from: number, to: number) => void; kind: PlotKind; series: ChartSeriesInput[]; hidden: ReadonlySet<string>; asOf?: string; unit: string; yLabel?: string; xLabel?: string }) {
  const cats = categories(all)
  const series = all.filter((s) => !hidden.has(s.id))
  const [hover, setHover] = useState<number | null>(null)
  const [dragFrom, setDragFrom] = useState<number | null>(null)
  const [pinned, setPinned] = useState<number | null>(null)
  const [announce, setAnnounce] = useState('')
  const bars = kind === 'BAR' || kind === 'STACKED_BAR'
  const stackedArea = kind === 'STACKED_AREA'
  const drawn = stackedArea ? cumulativeSeries(series, cats) : series
  const scaleSeries = kind === 'STACKED_BAR' ? stackedSeriesForScale(series, cats) : drawn
  const y = yScale(scaleSeries, BOX, bars || kind === 'AREA' || stackedArea)
  const xs = bars ? null : xPositions(cats.length, BOX)
  const stride = labelStride(cats.length, 8)
  const band = (BOX.width - BOX.left - BOX.right) / Math.max(1, cats.length)
  const baseline = y.at(Math.max(0, y.min))
  const barList = kind === 'STACKED_BAR' ? stackedBars(series, cats, BOX, y) : kind === 'BAR' ? groupedBars(series, cats, BOX, y) : []
  const centres = xs ?? cats.map((_, i) => BOX.left + band * (i + 0.5))
  const active = hover ?? pinned
  const readout = active === null ? null : readoutAt(all, cats, active, hidden, asOf)
  const label = (c: string | number) => series.flatMap((s) => s.points).find((p) => p.x === c)?.label ?? String(c)
  const indexAt = (e: PointerEvent<HTMLDivElement>) => {
    const r = e.currentTarget.getBoundingClientRect()
    const x = toViewX(e.clientX, r.left, r.width, W)
    return bars ? bandIndex(x, BOX, cats.length) : nearestIndex(x, centres)
  }
  const announceAt = (i: number | null) => setAnnounce(i === null ? '' : readoutAt(all, cats, i, hidden, asOf)?.text ?? '')
  const onKey = (e: KeyboardEvent<HTMLDivElement>) => {
    if (e.key === 'Escape') { setHover(null); setPinned(null); setAnnounce(''); return }
    if (e.key === 'Enter' || e.key === ' ') { e.preventDefault(); const next = pinNext(pinned, hover ?? pinned); setPinned(next); return }
    const next = stepIndex(active, e.key, cats.length)
    if (next === null) return
    e.preventDefault()
    setHover(next)
    announceAt(next)
  }
  return (
    <>
    <div
      className="chart__plot"
      tabIndex={0}
      role="application"
      aria-label={`Interactive chart. ${cats.length} points. Use the arrow keys to read each point, Enter to keep one, Escape to clear.`}
      onPointerMove={(e) => { if (e.pointerType !== 'touch') setHover(indexAt(e)) }}
      onPointerLeave={() => setHover(null)}
      onPointerDown={(e) => { const at = indexAt(e); if (onBrush && e.pointerType !== 'touch') setDragFrom(at); const next = pinNext(pinned, at); setPinned(next); if (e.pointerType === 'touch') setHover(null); announceAt(next) }}
      onPointerUp={(e) => { if (dragFrom !== null && onBrush) { const to = indexAt(e); if (to !== null && Math.abs(to - dragFrom) >= 2) { setPinned(null); onBrush(dragFrom, to) } } setDragFrom(null) }}
      onKeyDown={onKey}
      onBlur={() => setHover(null)}
    >
    <svg className="chart__svg" viewBox={`0 0 ${W} ${H}`} role="img" aria-hidden="true" focusable="false">
      {y.ticks.map((t) => (
        <g key={t}>
          <line x1={BOX.left} x2={W - BOX.right} y1={y.at(t)} y2={y.at(t)} className="chart__grid" />
          <text x={BOX.left - 6} y={y.at(t)} textAnchor="end" dominantBaseline="middle" className="chart__tick">{formatValue(t, unit, { compact: true })}</text>
        </g>
      ))}
      {cats.map((c, i) => i % stride === 0 && (
        <text key={String(c)} x={xs ? xs[i] : BOX.left + band * (i + 0.5)} y={H - BOX.bottom + 18} textAnchor="middle" className="chart__tick">{label(c)}</text>
      ))}
      {yLabel && <text x={12} y={BOX.top + 4} className="chart__axis" transform={`rotate(-90 12 ${H / 2})`} textAnchor="middle" dy="0" >{yLabel}</text>}
      {xLabel && <text x={(BOX.left + W - BOX.right) / 2} y={H - 2} textAnchor="middle" className="chart__axis">{xLabel}</text>}
      {active !== null && (bars
        ? <rect x={BOX.left + band * active} y={BOX.top} width={band} height={H - BOX.top - BOX.bottom} className="chart__band" />
        : <line x1={centres[active]} x2={centres[active]} y1={BOX.top} y2={H - BOX.bottom} className="chart__crosshair" />)}
      {barList.map((b, i) => <rect key={i} x={b.x} y={b.y} width={b.width} height={b.height} fill={COLOURS[b.series % 5]} stroke="var(--bg)" strokeWidth="1" />)}
      {xs && stackedArea && [...drawn].reverse().map((s, ri) => {
        const si = drawn.length - 1 - ri
        return <g key={`fill-${s.id}`}>{segments(cats.map((c) => valueAt(s, c)), xs, y.at).map((g, i) => <path key={i} d={areaPath(g, baseline)} fill={COLOURS[si % 5]} fillOpacity="0.28" stroke="none" />)}</g>
      })}
      {xs && drawn.map((s, si) => {
        const segs = segments(cats.map((c) => valueAt(s, c)), xs, y.at)
        return (
          <g key={s.id} stroke={COLOURS[si % 5]} fill="none">
            {kind === 'AREA' && si === 0 && segs.map((g, i) => <path key={`a${i}`} d={areaPath(g, baseline)} fill={COLOURS[0]} fillOpacity="0.15" stroke="none" />)}
            {segs.map((g, i) => <path key={i} d={linePath(g)} strokeWidth="2.5" strokeDasharray={DASHES[si % 5]} strokeLinejoin="round" strokeLinecap="round" />)}
            {segs.flatMap((g) => g.points).map((p, i) => <circle key={i} cx={p.x} cy={p.y} r="3" fill="var(--bg)" strokeWidth="2" />)}
          </g>
        )
      })}
      {active !== null && !bars && drawn.map((s, si) => {
        const v = valueAt(s, cats[active])
        return v === null ? null : <circle key={s.id} cx={centres[active]} cy={y.at(v)} r="6" fill="var(--bg)" stroke={COLOURS[si % 5]} strokeWidth="3" />
      })}
    </svg>
    </div>
    <div className="chart__readout" data-active={readout ? 'true' : 'false'}>
      {readout ? (
        <>
          <strong>{readout.title}</strong>
          <ul>{readout.rows.map((r) => <li key={r.seriesId}><span>{r.name}</span> <strong>{r.value}</strong></li>)}</ul>
          {readout.asOf && <span className="muted">As of {readout.asOf}</span>}
          {pinned !== null && <span className="muted"> Kept. Tap the same point to clear.</span>}
        </>
      ) : <span className="muted">Point at, tap or arrow through the chart to read a value.</span>}
    </div>
    <p className="visually-hidden" aria-live="polite" role="status">{announce}</p>
    </>
  )
}

function Funnel({ series, unit }: { series: ChartSeriesInput | undefined; unit: string }) {
  const steps = funnelSteps(series)
  return (
    <ol className="funnel">
      {steps.map((s, i) => (
        <li key={i} className="funnel__step">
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

function DataGrid({ series }: { series: ChartSeriesInput[] }) {
  const cats = categories(series)
  return (
    <div className="table-wrap">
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
    </div>
  )
}

/** Horizontal bars as rows (label, bar, value): they read well on a phone and scale to long labels. Not a plot, so the text is real text. */
function HBars({ series, unit }: { series: ChartSeriesInput | undefined; unit: string }) {
  const rows = hbarRows(series)
  return (
    <ul className="hbars">
      {rows.map((r, i) => (
        <li key={i} className="hbars__row">
          <span className="hbars__label">{r.label}</span>
          <span className="hbars__track" aria-hidden="true"><span className="hbars__bar" style={{ width: `${r.width * 100}%` }} /></span>
          <span className="hbars__value">{r.value === null ? NOT_AVAILABLE : formatValue(r.value, unit)}</span>
        </li>
      ))}
    </ul>
  )
}

/** A donut of shares, with a legend that carries every value and share as text (and a swatch plus a pattern so colour is not the only cue). */
function Donut({ series, unit }: { series: ChartSeriesInput | undefined; unit: string }) {
  const slices = donutSlices(series, 110, 110, 100, 62)
  const total = slices.reduce((a, s) => a + s.value, 0)
  return (
    <div className="donut">
      <svg viewBox="0 0 220 220" className="donut__svg" aria-hidden="true" focusable="false">
        {slices.map((s, i) => <path key={s.index} d={s.path} fill={COLOURS[i % 5]} stroke="var(--bg)" strokeWidth="2" />)}
        <text x="110" y="106" textAnchor="middle" className="donut__total">{formatValue(total, unit, { compact: true })}</text>
        <text x="110" y="126" textAnchor="middle" className="chart__tick">total</text>
      </svg>
      <ul className="donut__legend">
        {slices.map((s, i) => (
          <li key={s.index}>
            <svg width="28" height="10" aria-hidden="true"><line x1="0" y1="5" x2="28" y2="5" stroke={COLOURS[i % 5]} strokeWidth="3" strokeDasharray={DASHES[i % 5]} /></svg>
            <span>{s.label}</span> <strong>{formatValue(s.value, unit)}</strong> <span className="muted">({formatValue(s.share, 'PERCENT')})</span>
          </li>
        ))}
      </ul>
    </div>
  )
}

/** A heat map: rows are series, columns are categories, each row graded on its own scale. Every cell prints its value; the small meter repeats the level without colour. */
function Heat({ series }: { series: ChartSeriesInput[] }) {
  const grid = heatGrid(series)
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
                <td key={i} className={c.value === null ? 'heat__cell heat__cell--na' : 'heat__cell'} style={{ ['--level' as string]: c.level }}>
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
