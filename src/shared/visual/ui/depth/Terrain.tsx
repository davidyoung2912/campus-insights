import { valueWords } from '../../logic/model'
import { block, drawOrder, heights, project, viewBox, type Tilt } from '../../logic/iso'
import { groupBy } from '../../logic/layout'
import type { RenderProps } from '../context'
import { IsoBlock } from '../IsoBlock'

const SIZE = 30
const STEP = 38
const TALLEST = 70

/** A grid of columns: across by lane (weeks), back by group (categories). Height is the value, from zero; projected columns are hatched. */
export default function Terrain({ ctx, tilt }: RenderProps & { tilt: Tilt }) {
  const { marks } = ctx.data
  const lanes = groupBy(marks, (m) => m.lane ?? '').map(([l]) => l)
  const groups = groupBy(marks, (m) => m.group ?? '').map(([g]) => g)
  const tall = heights(marks.map((m) => (m.hidden ? 0 : m.value)), TALLEST)
  const cells = marks.map((m, i) => {
    const gx = lanes.indexOf(m.lane ?? '') * STEP
    const gy = groups.indexOf(m.group ?? '') * STEP
    return { m, gx, gy, b: block(gx, gy, SIZE, SIZE, tall[i]!, tilt) }
  })
  const view = viewBox(cells.map((c) => c.b), 70, 30)
  return (
    <svg viewBox={view} className="vis-svg vis-terrain" role="group" aria-label={ctx.data.title}>
      {drawOrder(cells).map((c) => (
        <g key={c.m.id} role="button" {...ctx.props(c.m, 'vis-column')}>
          <IsoBlock block={c.b} />
          <text x={c.b.cap.x} y={c.b.cap.y + 4} textAnchor="middle" className="vis-small" aria-hidden="true">{valueWords(c.m)}</text>
        </g>
      ))}
      {lanes.map((l, i) => {
        const p = project(i * STEP + SIZE / 2, groups.length * STEP + 8, 0, tilt)
        return <text key={l} x={p.x} y={p.y + 6} textAnchor="end" className="vis-small" aria-hidden="true">{l}</text>
      })}
      {groups.map((g, i) => {
        const p = project(lanes.length * STEP + 8, i * STEP + SIZE / 2, 0, tilt)
        return <text key={g} x={p.x} y={p.y + 6} className="vis-small" aria-hidden="true">{g}</text>
      })}
    </svg>
  )
}
