import { valueWords } from '../../logic/model'
import { flowLevels, groupBy } from '../../logic/layout'
import { glyph, type RenderProps } from '../context'

const W = 130
const H = 46
const GAP_X = 40
const GAP_Y = 18
const LIFT = 5

/** Stages as raised nodes with links between them, each with the count the server sent. */
export default function FlowMap({ ctx }: RenderProps) {
  const { marks } = ctx.data
  const level = flowLevels(marks)
  const columns = groupBy(marks, (m) => String(level.get(m.id)))
  const at = new Map(columns.flatMap(([col, list]) => list.map((m, row) => [m.id, { x: Number(col) * (W + GAP_X) + 4, y: row * (H + GAP_Y) + 4 }] as const)))
  const width = columns.length * (W + GAP_X) - GAP_X + 12
  const height = Math.max(...columns.map(([, l]) => l.length)) * (H + GAP_Y) + 4
  return (
    <div className="vis-scroll">
      <svg viewBox={`0 0 ${width} ${height}`} style={{ minWidth: `${width * 0.8}px` }} className="vis-svg vis-flowmap" role="group" aria-label={ctx.data.title}>
        {marks.flatMap((m) => (m.to ?? []).flatMap((id) => {
          const a = at.get(m.id)!
          const b = at.get(id)
          return b ? <path key={`${m.id}-${id}`} className="vis-link" aria-hidden="true" d={`M ${a.x + W} ${a.y + H / 2} C ${a.x + W + GAP_X} ${a.y + H / 2}, ${b.x - GAP_X} ${b.y + H / 2}, ${b.x} ${b.y + H / 2}`} /> : []
        }))}
        {marks.map((m) => {
          const p = at.get(m.id)!
          return (
            <g key={m.id} role="button" {...ctx.props(m, 'vis-node')}>
              <rect x={p.x + LIFT} y={p.y + LIFT} width={W - LIFT} height={H - LIFT} rx="8" className="vis-node__shadow" />
              <rect x={p.x} y={p.y} width={W - LIFT} height={H - LIFT} rx="8" className="vis-node__face" />
              <text x={p.x + 8} y={p.y + 18} className="vis-small vis-small--strong" aria-hidden="true">{glyph(m)} {m.label}</text>
              <text x={p.x + 8} y={p.y + 33} className="vis-small" aria-hidden="true">{valueWords(m)}</text>
            </g>
          )
        })}
      </svg>
    </div>
  )
}
