import { useState } from 'react'
import type { Mark } from '../logic/chartInsight'
import { formatValue } from '../logic/format'
import { flowLayout } from '../logic/sankey'
import type { ChartSeriesInput } from '../logic/chart'

const W = 640
const H = 320
const COLOURS = ['var(--primary)', 'var(--teal)', 'var(--pink)', 'var(--plum)', 'var(--gold-text)']

/** A flow diagram (sources to outcomes). Loaded on demand with d3-sankey (ADR-013). The SVG is decorative: the list below gives every link's value, and the data table has the rest. */
export default function SankeyChart({ series, unit, marks }: { series: ChartSeriesInput[]; unit: string; marks: readonly Mark[] }) {
  const [hot, setHot] = useState<number | null>(null)
  const flow = flowLayout(series, W - 150, H)
  if (!flow) return <p className="muted">No flow to show.</p>
  const seriesOf = (id: string) => series.find((s) => `o:${s.id}` === id)?.id
  const sourceOf = (id: string) => id.slice(2)
  const cls = (base: string, i: number, source: string, target: string) => {
    const on = marks.length > 0 && marks.some((m) => (m.label === undefined || m.label === sourceOf(source)) && (m.seriesId === undefined || m.seriesId === seriesOf(target)))
    return `${base} spot-able${on ? ' is-spot' : ''}${hot === i ? ' is-hot' : ''}`
  }
  const colourOf = (id: string) => COLOURS[Math.max(0, series.findIndex((s) => `o:${s.id}` === id)) % 5]
  return (
    <div className="sankey">
      <svg viewBox={`0 0 ${W} ${H}`} className="sankey__svg" aria-hidden="true" focusable="false">
        <g transform="translate(70,0)">
          {flow.links.map((l, i) => <path key={i} d={l.path} fill="none" stroke={colourOf(l.target)} strokeOpacity="0.4" strokeWidth={l.width} className={cls('sankey__link', i, l.source, l.target)} onPointerEnter={(e) => { if (e.pointerType === 'mouse') setHot(i) }} onPointerLeave={(e) => { if (e.pointerType === 'mouse') setHot(null) }} onClick={() => setHot(hot === i ? null : i)} />)}
          {flow.nodes.map((n) => (
            <g key={n.id}>
              <rect x={n.x} y={n.y} width={n.width} height={Math.max(1, n.height)} rx="2" fill={n.side === 'outcome' ? colourOf(n.id) : 'var(--text)'} />
              <text x={n.side === 'source' ? n.x - 6 : n.x + n.width + 6} y={n.y + n.height / 2} dy="0.35em" textAnchor={n.side === 'source' ? 'end' : 'start'} className="sankey__label">
                {n.label.length > 11 ? `${n.label.slice(0, 10)}…` : n.label}
              </text>
            </g>
          ))}
        </g>
      </svg>
      <ul className="donut__legend">
        {flow.links.map((l, i) => (
          <li key={i} className={cls('donut__item', i, l.source, l.target)} onPointerEnter={(e) => { if (e.pointerType === 'mouse') setHot(i) }} onPointerLeave={(e) => { if (e.pointerType === 'mouse') setHot(null) }}><span>{l.label}</span> <strong>{formatValue(l.value, unit)}</strong> <span className="muted">({formatValue(l.value / flow.total, 'PERCENT')} of all)</span></li>
        ))}
      </ul>
    </div>
  )
}
