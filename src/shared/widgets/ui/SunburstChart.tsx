import { formatValue } from '../logic/format'
import { sunburst, type SunburstInput } from '../logic/sunburst'

const R = 150
const COLOURS = ['var(--primary)', 'var(--teal)', 'var(--pink)', 'var(--plum)', 'var(--gold-text)']

/** A two-ring sunburst: inner ring the groups, outer ring their parts, angle by value. Loaded on demand (d3-hierarchy and d3-shape, ADR-013). The SVG is decorative; the list gives every value. */
export default function SunburstChart({ rows, unit, groupNoun, partNoun }: { rows: SunburstInput[]; unit: string; groupNoun: string; partNoun: string }) {
  const arcs = sunburst(rows, R)
  if (!arcs) return <p className="muted">Nothing to show.</p>
  return (
    <div className="sunburst">
      <svg viewBox={`${-R} ${-R} ${R * 2} ${R * 2}`} className="sunburst__svg" aria-hidden="true" focusable="false">
        {arcs.map((a, i) => <path key={i} d={a.path} fill={COLOURS[a.groupIndex % 5]} fillOpacity={a.depth === 1 ? 0.95 : 0.6} stroke="var(--bg)" strokeWidth="1"><title>{`${a.group}${a.depth === 2 ? ` / ${a.label}` : ''}: ${formatValue(a.value, unit)}`}</title></path>)}
      </svg>
      <ul className="donut__legend" aria-label={`${groupNoun} and ${partNoun} shares`}>
        {arcs.filter((a) => a.depth === 1).map((g) => (
          <li key={g.label}>
            <svg width="14" height="14" aria-hidden="true"><rect width="14" height="14" rx="3" fill={COLOURS[g.groupIndex % 5]} /></svg>
            <strong>{g.label}</strong> {formatValue(g.value, unit)} <span className="muted">({formatValue(g.share, 'PERCENT')})</span>
            <span className="muted">: {arcs.filter((a) => a.depth === 2 && a.group === g.label).map((a) => `${a.label} ${formatValue(a.value, unit)}`).join(', ')}</span>
          </li>
        ))}
      </ul>
    </div>
  )
}
