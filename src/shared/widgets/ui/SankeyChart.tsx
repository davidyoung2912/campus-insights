import { formatValue } from '../logic/format'
import { flowLayout } from '../logic/sankey'
import type { ChartSeriesInput } from '../logic/chart'

const W = 640
const H = 320
const COLOURS = ['var(--primary)', 'var(--teal)', 'var(--pink)', 'var(--plum)', 'var(--gold-text)']

/** A flow diagram (sources to outcomes). Loaded on demand with d3-sankey (ADR-013). The SVG is decorative: the list below gives every link's value, and the data table has the rest. */
export default function SankeyChart({ series, unit }: { series: ChartSeriesInput[]; unit: string }) {
  const flow = flowLayout(series, W - 150, H)
  if (!flow) return <p className="muted">No flow to show.</p>
  const colourOf = (id: string) => COLOURS[Math.max(0, series.findIndex((s) => `o:${s.id}` === id)) % 5]
  return (
    <div className="sankey">
      <svg viewBox={`0 0 ${W} ${H}`} className="sankey__svg" aria-hidden="true" focusable="false">
        <g transform="translate(70,0)">
          {flow.links.map((l, i) => <path key={i} d={l.path} fill="none" stroke={colourOf(l.target)} strokeOpacity="0.4" strokeWidth={l.width} />)}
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
          <li key={i}><span>{l.label}</span> <strong>{formatValue(l.value, unit)}</strong> <span className="muted">({formatValue(l.value / flow.total, 'PERCENT')} of all)</span></li>
        ))}
      </ul>
    </div>
  )
}
