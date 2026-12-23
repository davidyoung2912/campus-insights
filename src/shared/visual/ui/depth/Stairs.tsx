import { valueWords } from '../../logic/model'
import { block, heights, project, viewBox } from '../../logic/iso'
import { groupBy } from '../../logic/layout'
import type { RenderProps } from '../context'
import { IsoBlock } from '../IsoBlock'

const SIZE = 26
const TALLEST = 100
const GAP = 40

/** Raised steps by period. Each group (basis) is its own flight, and nothing is stacked or added across them. */
export default function Stairs({ ctx }: RenderProps) {
  const { marks } = ctx.data
  const tall = heights(marks.map((m) => (m.hidden ? 0 : m.value)), TALLEST)
  const groups = groupBy(marks, (m) => m.group ?? '')
  const flights = groups.map(([group, list], n) => {
    // Each flight starts past all the ones before it.
    const at = groups.slice(0, n).reduce((a, [, l]) => a + l.length * SIZE + GAP, 0)
    return { group, at, steps: list.map((m, i) => ({ m, gx: at + i * SIZE, b: block(at + i * SIZE, -(at + i * SIZE), SIZE, SIZE, tall[marks.indexOf(m)]!) })) }
  })
  const all = flights.flatMap((f) => f.steps)
  return (
    <svg viewBox={viewBox(all.map((s) => s.b), 16, 44)} className="vis-svg vis-stairs" role="group" aria-label={ctx.data.title}>
      {flights.map((f) => (
        <g key={f.group}>
          {f.steps.map((s) => {
            const foot = project(s.gx + SIZE, -s.gx + SIZE, 0)
            return (
              <g key={s.m.id} role="button" {...ctx.props(s.m, 'vis-step')}>
                <IsoBlock block={s.b} />
                <text x={s.b.cap.x} y={s.b.cap.y - 16} textAnchor="middle" className="vis-small" aria-hidden="true">{valueWords(s.m)}</text>
                <text x={foot.x} y={foot.y + 14} textAnchor="middle" className="vis-small" aria-hidden="true">{s.m.lane ?? s.m.label}</text>
              </g>
            )
          })}
          {f.group && <text x={project(f.at + SIZE, -f.at + SIZE, 0).x - SIZE} y={project(f.at + SIZE, -f.at + SIZE, 0).y + 32} className="vis-small vis-small--strong" aria-hidden="true">{f.group}</text>}
        </g>
      ))}
    </svg>
  )
}
