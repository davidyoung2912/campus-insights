import { valueWords } from '../../logic/model'
import { block, drawOrder, heights, project, viewBox, MAX_BLOCKS, type Tilt } from '../../logic/iso'
import { groupBy } from '../../logic/layout'
import type { RenderProps } from '../context'
import { IsoBlock } from '../IsoBlock'

const SIZE = 24
const STEP = 32
const GROUP_GAP = 24
const TALLEST = 110

/** One shaded tower per item, grouped by region; height is the value, from zero. */
export default function Skyline({ ctx, tilt }: RenderProps & { tilt: Tilt }) {
  const groups = groupBy(ctx.data.marks.slice(0, MAX_BLOCKS), (m) => m.group ?? '')
  const ordered = groups.flatMap(([, list]) => list)
  const tall = heights(ordered.map((m) => (m.hidden ? 0 : m.value)), TALLEST)
  const towers = ordered.map((m, i) => {
    const offset = i * STEP + groups.findIndex(([g]) => g === (m.group ?? '')) * GROUP_GAP
    return { m, gx: offset, gy: -offset, b: block(offset, -offset, SIZE, SIZE, tall[i]!, tilt) }
  })
  const foot = (t: (typeof towers)[number]) => project(t.gx + SIZE, t.gy + SIZE, 0, tilt)
  return (
    <svg viewBox={viewBox(towers.map((t) => t.b), 16, 40)} className="vis-svg vis-skyline" role="group" aria-label={ctx.data.title}>
      {drawOrder(towers).map((t) => (
        <g key={t.m.id} role="button" {...ctx.props(t.m, 'vis-tower')}>
          <IsoBlock block={t.b} />
          <text x={t.b.cap.x} y={t.b.cap.y - 14} textAnchor="middle" className="vis-small" aria-hidden="true">{valueWords(t.m)}</text>
          <text x={foot(t).x} y={foot(t).y + 14} textAnchor="middle" className="vis-small" aria-hidden="true">{t.m.label}</text>
        </g>
      ))}
      {groups.map(([group, list]) => {
        const own = towers.filter((t) => list.includes(t.m))
        if (!group) return null
        const x = own.reduce((a, t) => a + foot(t).x, 0) / own.length
        return <text key={group} x={x} y={Math.max(...own.map((t) => foot(t).y)) + 30} textAnchor="middle" className="vis-small vis-small--strong" aria-hidden="true">{group}</text>
      })}
    </svg>
  )
}
