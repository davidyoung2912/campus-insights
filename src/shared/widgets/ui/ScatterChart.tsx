import { Link } from 'react-router'
import { formatValue } from '../logic/format'
import { scatter } from '../logic/scatter'
import { safeRoute } from '../logic/widgetModel'
import type { ChartSeriesInput } from '../logic/chart'

const W = 640
const H = 320

/** A scatter plot, one dot per entity, loaded on demand. Each dot with a route is a link, so it is reachable by keyboard; the list below carries every point as text. */
export default function ScatterChart({ series, unit, xLabel, yLabel }: { series: ChartSeriesInput | undefined; unit: string; xLabel?: string; yLabel?: string }) {
  const plot = scatter(series, W, H)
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
            <text x={44 + (W - 58) * f} y={H - 16} textAnchor="middle" className="scatter__tick">{formatValue(xAt(f), unit, { compact: true })}</text>
          </g>
        ))}
        <text x={W / 2} y={H - 2} textAnchor="middle" className="scatter__axis">{xLabel}</text>
        <text transform={`translate(10 ${H / 2}) rotate(-90)`} textAnchor="middle" className="scatter__axis">{yLabel}</text>
        {plot.dots.map((d, i) => {
          const to = safeRoute(d.route)
          const dot = <circle cx={d.cx} cy={d.cy} r="7" fill="var(--primary)" fillOpacity="0.8" stroke="var(--bg)" strokeWidth="1.5"><title>{d.label}</title></circle>
          return to ? <Link key={i} to={to} aria-label={`${d.label}: open detail`}>{dot}</Link> : <g key={i}>{dot}</g>
        })}
      </svg>
      <ul className="donut__legend">
        {plot.dots.map((d, i) => <li key={i}><span>{d.label}</span> <strong>{formatValue(d.xv, unit)}</strong> <span className="muted">across,</span> <strong>{formatValue(d.yv, unit)}</strong> <span className="muted">up</span></li>)}
      </ul>
    </div>
  )
}
