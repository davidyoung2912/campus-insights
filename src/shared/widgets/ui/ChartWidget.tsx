/* The plot is a keyboard-operable explorer (role=application: arrow keys, Enter, Escape, with a live readout), which the two rules below do not model. */
/* oxlint-disable jsx-a11y/no-noninteractive-element-interactions, jsx-a11y/no-noninteractive-tabindex */
import { useId, useState, type KeyboardEvent, type PointerEvent } from 'react'
import { areaPath, categories, funnelSteps, groupedBars, labelStride, linePath, segments, stackedBars, stackedSeriesForScale, textAlternative, valueAt, xPositions, yScale, type Box, type ChartKind, type ChartSeriesInput } from '../logic/chart'
import { formatDate, formatValue, NOT_AVAILABLE } from '../logic/format'
import type { ChartWidgetData } from '../../api/types'
import { toSeries } from '../logic/adapt'
import { bandIndex, nearestIndex, pinNext, readoutAt, reconcileHidden, stepIndex, toggleSeries, toViewX } from '../logic/chartInteraction'

const W = 640
const H = 280
const BOX: Box = { width: W, height: H, left: 52, right: 12, top: 12, bottom: 34 }
/** Series colours (theme tokens, each at least 3:1 on the page) plus a dash pattern, so series differ without colour. */
const COLOURS = ['var(--primary)', 'var(--teal)', 'var(--pink)', 'var(--plum)', 'var(--gold-text)']
const DASHES = ['', '6 4', '2 3', '10 4 2 4', '']

const known = (t: string): t is ChartKind => ['LINE', 'AREA', 'BAR', 'STACKED_BAR', 'FUNNEL'].includes(t)

/**
 * A chart drawn as plain SVG (no chart library: see ADR-012). A missing value is a gap in a line and no bar, never zero. The SVG is hidden from
 * assistive technology and replaced by a written summary plus a data table, so the same numbers are available without seeing the picture.
 */
export function ChartWidget({ chart, headingLevel = 3, asOfUtc }: { chart: ChartWidgetData; headingLevel?: 2 | 3; asOfUtc?: string }) {
  const id = useId()
  const series = toSeries(chart)
  const [hiddenRaw, setHidden] = useState<ReadonlySet<string>>(new Set())
  const hidden = reconcileHidden(hiddenRaw, series.map((s) => s.id))
  const kind = known(chart.widgetType) ? chart.widgetType : 'LINE'
  const unit = series[0]?.unit ?? 'COUNT'
  const empty = !series.some((s) => s.points.some((p) => typeof p.y === 'number'))
  const Heading = `h${headingLevel}` as 'h2' | 'h3'
  const summary = textAlternative(kind, chart.title, series)
  return (
    <figure className="chart" aria-labelledby={`${id}-t`} aria-describedby={`${id}-d`}>
      <Heading id={`${id}-t`} className="chart__title">{chart.title}</Heading>
      {chart.description && <p className="muted">{chart.description}</p>}
      <p id={`${id}-d`} className="visually-hidden">{summary}</p>
      {empty ? (
        <p className="chart__empty">{chart.emptyMessage ?? 'No values to chart for this selection.'}</p>
      ) : (
        <>
          {series.length > 1 && kind !== 'FUNNEL' && (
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
          {kind === 'FUNNEL' ? <Funnel series={series[0]} unit={unit} /> : <Plot kind={kind} series={series} hidden={hidden} asOf={asOfUtc ? formatDate(asOfUtc) : undefined} unit={unit} yLabel={chart.yAxisLabel} xLabel={chart.xAxisLabel} />}
          <details className="chart__data">
            <summary>View as a table</summary>
            <DataGrid series={series} />
          </details>
        </>
      )}
    </figure>
  )
}

function Plot({ kind, series: all, hidden, asOf, unit, yLabel, xLabel }: { kind: Exclude<ChartKind, 'FUNNEL'>; series: ChartSeriesInput[]; hidden: ReadonlySet<string>; asOf?: string; unit: string; yLabel?: string; xLabel?: string }) {
  const cats = categories(all)
  const series = all.filter((s) => !hidden.has(s.id))
  const [hover, setHover] = useState<number | null>(null)
  const [pinned, setPinned] = useState<number | null>(null)
  const [announce, setAnnounce] = useState('')
  const bars = kind === 'BAR' || kind === 'STACKED_BAR'
  const scaleSeries = kind === 'STACKED_BAR' ? stackedSeriesForScale(series, cats) : series
  const y = yScale(scaleSeries, BOX, bars || kind === 'AREA')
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
      onPointerDown={(e) => { const next = pinNext(pinned, indexAt(e)); setPinned(next); if (e.pointerType === 'touch') setHover(null); announceAt(next) }}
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
      {xs && series.map((s, si) => {
        const segs = segments(cats.map((c) => valueAt(s, c)), xs, y.at)
        return (
          <g key={s.id} stroke={COLOURS[si % 5]} fill="none">
            {kind === 'AREA' && si === 0 && segs.map((g, i) => <path key={`a${i}`} d={areaPath(g, baseline)} fill={COLOURS[0]} fillOpacity="0.15" stroke="none" />)}
            {segs.map((g, i) => <path key={i} d={linePath(g)} strokeWidth="2.5" strokeDasharray={DASHES[si % 5]} strokeLinejoin="round" strokeLinecap="round" />)}
            {segs.flatMap((g) => g.points).map((p, i) => <circle key={i} cx={p.x} cy={p.y} r="3" fill="var(--bg)" strokeWidth="2" />)}
          </g>
        )
      })}
      {active !== null && !bars && series.map((s) => {
        const v = valueAt(s, cats[active])
        const si = all.indexOf(s)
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
