import { valueWords } from '../../logic/model'
import { flowLevels, groupBy, wrapWords } from '../../logic/layout'
import { glyph, type RenderProps } from '../context'

const W = 150
/** A node with a one-line name; each further line of the longest name adds LINE to every node. */
const H = 46
const LINE = 14
/** About what fits across a node in bold 11px. */
const NAME_CHARS = 20
const GAP_X = 40
const GAP_Y = 18
const LIFT = 5

/** Stages as raised nodes with links between them, each with the count the server sent. */
export default function FlowMap({ ctx }: RenderProps) {
  const { marks } = ctx.data
  const level = flowLevels(marks)
  const columns = groupBy(marks, (m) => String(level.get(m.id)))
  const names = new Map(marks.map((m) => [m.id, wrapWords(`${glyph(m)} ${m.label}`.trim(), NAME_CHARS)] as const))
  const extra = (Math.max(1, ...[...names.values()].map((l) => l.length)) - 1) * LINE
  const h = H + extra
  const at = new Map(columns.flatMap(([col, list]) => list.map((m, row) => [m.id, { x: Number(col) * (W + GAP_X) + 4, y: row * (h + GAP_Y) + 4 }] as const)))
  const width = columns.length * (W + GAP_X) - GAP_X + 12
  const height = Math.max(...columns.map(([, l]) => l.length)) * (h + GAP_Y) + 4
  return (
    <div className="vis-scroll">
      <svg viewBox={`0 0 ${width} ${height}`} style={{ minWidth: `${width * 0.8}px` }} className="vis-svg vis-flowmap" role="group" aria-label={ctx.data.title}>
        {marks.flatMap((m) => (m.to ?? []).flatMap((id) => {
          const a = at.get(m.id)!
          const b = at.get(id)
          return b ? <path key={`${m.id}-${id}`} className="vis-link" aria-hidden="true" d={`M ${a.x + W} ${a.y + h / 2} C ${a.x + W + GAP_X} ${a.y + h / 2}, ${b.x - GAP_X} ${b.y + h / 2}, ${b.x} ${b.y + h / 2}`} /> : []
        }))}
        {marks.map((m) => {
          const p = at.get(m.id)!
          return (
            <g key={m.id} role="button" {...ctx.props(m, 'vis-node')}>
              <rect x={p.x + LIFT} y={p.y + LIFT} width={W - LIFT} height={h - LIFT} rx="8" className="vis-node__shadow" />
              <rect x={p.x} y={p.y} width={W - LIFT} height={h - LIFT} rx="8" className="vis-node__face" />
              <text x={p.x + 8} y={p.y + 18} className="vis-small vis-small--strong" aria-hidden="true">
                {names.get(m.id)!.map((line, i) => <tspan key={i} x={p.x + 8} dy={i === 0 ? 0 : LINE}>{line}</tspan>)}
              </text>
              <text x={p.x + 8} y={p.y + 33 + extra} className="vis-small" aria-hidden="true">{valueWords(m)}</text>
            </g>
          )
        })}
      </svg>
    </div>
  )
}
