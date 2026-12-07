/* Each line is a focus stop so its sentence can be read with the keyboard; it is not a control. */
/* oxlint-disable jsx-a11y/no-noninteractive-tabindex */
import type { Mark } from '../logic/chartInsight'
import type { ChartSeriesInput } from '../logic/chart'
import { formatValue } from '../logic/format'
import { slope } from '../logic/slope'
import { useHighlight } from './useHighlight'

const W = 640
const H = 320
const L = 150
const R = W - 150

/** A slope chart for two series. Rising lines are solid with an up arrow, falling lines are dashed with a down arrow, level lines are dotted, so direction never depends on colour. */
export default function SlopeChart({ series, marks }: { series: readonly ChartSeriesInput[]; marks: readonly Mark[] }) {
  const s = slope(series, H)
  const h = useHighlight(marks)
  if (!s) return <p className="muted">These two series cannot be compared side by side.</p>
  const short = (t: string) => (t.length > 16 ? `${t.slice(0, 15)}…` : t)
  return (
    <div className="slope">
      <svg viewBox={`0 0 ${W} ${H}`} className="slope__svg" role="group" aria-label={`${s.aName} to ${s.bName} for ${s.rows.length} items; every item is listed below`}>
        <text x={L} y={12} textAnchor="middle" className="slope__head">{short(s.aName)}</text>
        <text x={R} y={12} textAnchor="middle" className="slope__head">{short(s.bName)}</text>
        <line x1={L} x2={L} y1={20} y2={H - 8} className="slope__axis" />
        <line x1={R} x2={R} y1={20} y2={H - 8} className="slope__axis" />
        {s.rows.map((r, i) => (
          <g key={i} tabIndex={0} role="img" aria-label={r.text} className={h.cls(`slope__row slope__row--${r.direction}`, r.label)} {...h.on(r.label)}>
            <line x1={L} y1={r.ya} x2={R} y2={r.yb} className="slope__line" />
            <circle cx={L} cy={r.ya} r="4" className="slope__dot" />
            <circle cx={R} cy={r.yb} r="4" className="slope__dot" />
            <text x={L - 10} y={r.labelYa} textAnchor="end" dominantBaseline="middle" className="slope__label">{short(r.label)} {formatValue(r.a, s.unit, { compact: true })}</text>
            <text x={R + 10} y={r.labelYb} dominantBaseline="middle" className="slope__label">{formatValue(r.b, s.unit, { compact: true })} {r.direction === 'up' ? '▲' : r.direction === 'down' ? '▼' : '='}</text>
          </g>
        ))}
      </svg>
      {s.skipped.length > 0 && <p className="muted">Left out because one end has no value: {s.skipped.join(', ')}.</p>}
      <ul className="donut__legend">
        {s.rows.map((r, i) => <li key={i} className={h.cls('donut__item', r.label)} {...h.on(r.label)}>{r.text}</li>)}
      </ul>
    </div>
  )
}
