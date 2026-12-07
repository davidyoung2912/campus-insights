import { useState } from 'react'
import type { Mark } from '../logic/chartInsight'
import type { ChartSeriesInput } from '../logic/chart'
import { radar } from '../logic/radar'
import { formatValue } from '../logic/format'
import { useHighlight } from './useHighlight'

const SIZE = 360
const COLOURS = ['var(--primary)', 'var(--teal)', 'var(--pink)', 'var(--plum)', 'var(--gold-text)']
const DASHES = ['', '6 4', '2 3', '10 4 2 4', '']

/** A profile (radar) chart on one zero-based scale. Each series has its own colour and dash pattern; its values are also listed as text, and a series with a missing value shows points only. */
export default function RadarChart({ series, unit, marks }: { series: readonly ChartSeriesInput[]; unit: string; marks: readonly Mark[] }) {
  const r = radar(series, SIZE)
  const h = useHighlight(marks)
  const [solo, setSolo] = useState<string | null>(null)
  if (!r) return <p className="muted">This data cannot be drawn as a profile.</p>
  return (
    <div className="radar">
      <svg viewBox={`0 0 ${SIZE} ${SIZE}`} className="radar__svg" role="group" aria-label={`Profile of ${r.shapes.length} series across ${r.axes.length} measures; every value is listed below`}>
        {r.rings.map((g) => <polygon key={g.value} points={g.polygon} className="radar__ring" />)}
        {r.axes.map((a, i) => <line key={i} x1={r.cx} y1={r.cy} x2={a.x} y2={a.y} className="radar__spoke" />)}
        {r.rings.map((g, i) => <text key={`t${g.value}`} x={r.cx + 4} y={r.cy - (i + 1) * ((SIZE / 2 - 64) / r.rings.length) - 2} className="radar__tick">{g.text}</text>)}
        {r.axes.map((a, i) => <text key={`l${i}`} x={a.lx} y={a.ly} textAnchor={a.anchor} dominantBaseline="middle" className={h.cls('radar__axis', a.label)} {...h.on(a.label)}>{a.label.length > 16 ? `${a.label.slice(0, 15)}…` : a.label}</text>)}
        {r.shapes.map((s, i) => (solo === null || solo === s.id) && (
          <g key={s.id} className={h.cls('radar__shape', s.name, s.id)} style={{ ['--i' as string]: i }}>
            {s.polygon && <polygon points={s.polygon} fill={COLOURS[i % 5]} fillOpacity="0.14" stroke={COLOURS[i % 5]} strokeWidth="2.5" strokeDasharray={DASHES[i % 5]} strokeLinejoin="round" />}
            {s.points.map((p, k) => p.value !== null && <circle key={k} cx={p.x} cy={p.y} r="3.5" fill="var(--bg)" stroke={COLOURS[i % 5]} strokeWidth="2"><title>{`${s.name}, ${p.label}: ${formatValue(p.value, unit)}`}</title></circle>)}
          </g>
        ))}
      </svg>
      <ul className="donut__legend">
        {r.shapes.map((s, i) => (
          <li key={s.id} className={h.cls('donut__item', s.name, s.id)} {...h.on(s.name)}>
            <button type="button" className="chart__toggle" aria-pressed={solo === s.id} onClick={() => setSolo(solo === s.id ? null : s.id)}>
              <svg width="28" height="10" aria-hidden="true"><line x1="0" y1="5" x2="28" y2="5" stroke={COLOURS[i % 5]} strokeWidth="3" strokeDasharray={DASHES[i % 5]} /></svg> {s.name}
              <span className="visually-hidden">{solo === s.id ? ', shown alone. Press to show all.' : '. Press to show only this series.'}</span>
            </button>
            <span className="muted"> {s.text.slice(s.name.length + 2)}</span>
          </li>
        ))}
      </ul>
    </div>
  )
}
