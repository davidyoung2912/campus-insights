import { dateAxis } from '../../logic/dates'
import { dayText } from '../../logic/model'
import { glyph, type RenderProps } from '../context'

const W = 360
const ROW = 34
const LEFT = 8
const RIGHT = 8
const BAR = 16

/** Steps laid against dates with what holds up what. A step runs from its date to its end; a line joins it to what waits for it. */
export default function River({ ctx }: RenderProps) {
  const { data } = ctx
  const axis = dateAxis([...data.marks.flatMap((m) => [m.date, m.end]), ctx.showToday ? data.today : undefined])
  if (!axis) return null
  const x = (at: number) => LEFT + at * (W - LEFT - RIGHT - 24)
  const placed = data.marks.map((m, i) => {
    const from = x(axis.at(m.date) ?? 0)
    return { m, y: i * ROW + 16, from, to: Math.max(from + 24, x(axis.at(m.end ?? m.date) ?? 0)) }
  })
  const at = new Map(placed.map((p) => [p.m.id, p]))
  const today = ctx.showToday ? axis.at(data.today) : null
  const height = data.marks.length * ROW + 24
  return (
    <svg viewBox={`0 0 ${W} ${height}`} className="vis-svg vis-river" role="group" aria-label={data.title}>
      {placed.flatMap((p) => (p.m.to ?? []).flatMap((id) => {
        const next = at.get(id)
        return next ? <path key={`${p.m.id}-${id}`} className="vis-link" aria-hidden="true" d={`M ${p.to} ${p.y} C ${p.to + 24} ${p.y}, ${next.from - 24} ${next.y}, ${next.from} ${next.y}`} /> : []
      }))}
      {placed.map((p) => (
        <g key={p.m.id} role="button" {...ctx.props(p.m, 'vis-reach')}>
          <rect x={p.from} y={p.y - BAR / 2} width={p.to - p.from} height={BAR} rx={BAR / 2} className="vis-fill" />
          <text x={p.from + (p.to - p.from) / 2} y={p.y + 4} textAnchor="middle" className="vis-dot__glyph" aria-hidden="true">{glyph(p.m)}</text>
          <text x={p.from > W / 2 ? p.to : p.from} y={p.y - BAR / 2 - 3} textAnchor={p.from > W / 2 ? 'end' : 'start'} className="vis-small" aria-hidden="true">{p.m.label}</text>
        </g>
      ))}
      {today !== null && (
        <g className="vis-today" aria-hidden="true">
          <line x1={x(today)} x2={x(today)} y1="0" y2={height - 14} />
          <text x={x(today)} y={height - 2} textAnchor="middle" className="vis-small">Today {dayText(data.today!)}</text>
        </g>
      )}
    </svg>
  )
}
