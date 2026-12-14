import { useState } from 'react'
import { Link } from 'react-router'
import { isMarked, type Mark } from '../logic/chartInsight'
import { formatValue } from '../logic/format'
import { scatter } from '../logic/scatter'
import { safeRoute } from '../logic/widgetModel'
import type { ChartSeriesInput } from '../logic/chart'

const W = 640
const H = 320

/** A scatter plot, one dot per entity, loaded on demand. Each dot with a route is a link, so it is reachable by keyboard; the list below carries every point as text. */
export default function ScatterChart({ series, unit, xLabel, yLabel, marks }: { series: ChartSeriesInput | undefined; unit: string; xLabel?: string; yLabel?: string; marks: readonly Mark[] }) {
  const plot = scatter(series, W, H)
  const xUnit = series?.xUnit ?? unit
  const [hot, setHot] = useState<number | null>(null)
  if (!plot) return <p className="muted">Not enough points to plot.</p>
  const ticks = [0, 0.5, 1]
  const xAt = (f: number) => plot.xmin + (plot.xmax - plot.xmin) * f
  const yAt = (f: number) => plot.ymin + (plot.ymax - plot.ymin) * f
  return (
    <div className="scatter">
      <svg viewBox={`0 0 ${W} ${H}`} className="scatter__svg" role="group" aria-label={`${yLabel ?? 'Value'} against ${xLabel ?? 'measure'}, ${plot.dots.length} points; every point is listed below`}>
        {ticks.map((f) => (
          <g key={f}>
            <line x1={44} x2={W - 14} y1={12 + (H - 46) * (1 - f)} y2={12 + (H - 46) * (1 - f)} stroke="var(--border)" strokeDasharray="3 4" />
            <text x={40} y={12 + (H - 46) * (1 - f)} dy="0.35em" textAnchor="end" className="scatter__tick">{formatValue(yAt(f), unit, { compact: true })}</text>
            <text x={44 + (W - 58) * f} y={H - 16} textAnchor="middle" className="scatter__tick">{formatValue(xAt(f), xUnit, { compact: true })}</text>
          </g>
        ))}
        <text x={W / 2} y={H - 2} textAnchor="middle" className="scatter__axis">{xLabel}</text>
        <text transform={`translate(10 ${H / 2}) rotate(-90)`} textAnchor="middle" className="scatter__axis">{yLabel}</text>
        {plot.dots.map((d, i) => {
          const to = safeRoute(d.route)
          const on = marks.length > 0 && isMarked(marks, d.label)
          const dot = <circle cx={d.cx} cy={d.cy} r="7" fill="var(--primary)" fillOpacity="0.8" stroke="var(--bg)" strokeWidth="1.5" className={`scatter__dot spot-able${on ? ' is-spot' : ''}${hot === i ? ' is-hot' : ''}`}><title>{d.label}</title></circle>
          const ev = { onPointerEnter: (e: React.PointerEvent) => { if (e.pointerType === 'mouse') setHot(i) }, onPointerLeave: (e: React.PointerEvent) => { if (e.pointerType === 'mouse') setHot(null) }, onClick: () => setHot(hot === i ? null : i) }
          return to ? <Link key={i} to={to} aria-label={`${d.label}: open detail`} {...ev}>{dot}</Link> : <g key={i} {...ev}>{dot}</g>
        })}
        {hot !== null && plot.dots[hot] && (
          <g pointerEvents="none" className="scatter__tip">
            <rect x={Math.min(W - 150, Math.max(46, plot.dots[hot].cx - 70))} y={Math.max(2, plot.dots[hot].cy - 46)} width="140" height="32" rx="6" className="scatter__tipbox" />
            <text x={Math.min(W - 150, Math.max(46, plot.dots[hot].cx - 70)) + 70} y={Math.max(2, plot.dots[hot].cy - 46) + 14} textAnchor="middle" className="scatter__tiplabel">{plot.dots[hot].label.length > 22 ? `${plot.dots[hot].label.slice(0, 21)}…` : plot.dots[hot].label}</text>
            <text x={Math.min(W - 150, Math.max(46, plot.dots[hot].cx - 70)) + 70} y={Math.max(2, plot.dots[hot].cy - 46) + 27} textAnchor="middle" className="scatter__tipvalue">{formatValue(plot.dots[hot].xv, xUnit, { compact: true })} across, {formatValue(plot.dots[hot].yv, unit, { compact: true })} up</text>
          </g>
        )}
      </svg>
      <ul className="donut__legend">
        {plot.dots.map((d, i) => <li key={i} className={`donut__item spot-able${marks.length > 0 && isMarked(marks, d.label) ? ' is-spot' : ''}${hot === i ? ' is-hot' : ''}`} onPointerEnter={(e) => { if (e.pointerType === 'mouse') setHot(i) }} onPointerLeave={(e) => { if (e.pointerType === 'mouse') setHot(null) }}><span>{d.label}</span> <strong>{formatValue(d.xv, xUnit)}</strong> <span className="muted">across,</span> <strong>{formatValue(d.yv, unit)}</strong> <span className="muted">up</span></li>)}
      </ul>
    </div>
  )
}
