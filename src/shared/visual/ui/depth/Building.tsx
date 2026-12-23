import { block, project, viewBox, MAX_BLOCKS, type Tilt } from '../../logic/iso'
import { groupBy } from '../../logic/layout'
import { glyph, type RenderProps } from '../context'
import { IsoBlock } from '../IsoBlock'

const SIZE = 20
const GAP = 3
const FLOOR = SIZE + 6

/** Buildings of unit blocks, one row of blocks per floor where the floor is known: an illustration, not a floor plan. */
export default function Building({ ctx, tilt }: RenderProps & { tilt: Tilt }) {
  const grouped = groupBy(ctx.data.marks.slice(0, MAX_BLOCKS), (m) => m.group ?? '').map(([name, marks]) => {
    const floors = groupBy(marks, (m) => m.lane ?? '').sort(([a], [b]) => a.localeCompare(b, undefined, { numeric: true }))
    return { name, floors, width: (Math.max(...floors.map(([, l]) => l.length)) * (SIZE + GAP)) / 2 + 36 }
  })
  const buildings = grouped.map(({ name, floors }, n) => {
    // Each building stands past all the ones before it.
    const at = grouped.slice(0, n).reduce((a, b) => a + b.width, 0)
    const units = floors.flatMap(([, list], floor) => list.map((m, i) => {
      const gx = at + (i * (SIZE + GAP)) / 2
      const gy = -gx
      const b = block(gx, gy, SIZE, SIZE, SIZE, tilt)
      return { m, b, lift: floor * FLOOR }
    }))
    return { name, units, at }
  })
  const all = buildings.flatMap((b) => b.units)
  const lifted = all.map((u) => ({ ...u.b, top: u.b.top.split(' ').map((p) => { const [x, y] = p.split(','); return `${x},${Number(y) - u.lift}` }).join(' ') }))
  return (
    <svg viewBox={viewBox(lifted, 12, 30)} className="vis-svg vis-building" role="group" aria-label={`${ctx.data.title}, an illustration and not a floor plan`}>
      {buildings.map((building) => {
        const foot = project(building.at + SIZE, -building.at + SIZE, 0, tilt)
        return (
          <g key={building.name}>
            {building.units.map(({ m, b, lift }) => (
              <g key={m.id} role="button" {...ctx.props(m, 'vis-unit')} transform={`translate(0 ${-lift})`}>
                <IsoBlock block={b} />
                <text x={b.cap.x} y={b.cap.y + 4} textAnchor="middle" className="vis-unit__glyph" aria-hidden="true">{glyph(m)}</text>
              </g>
            ))}
            <text x={foot.x} y={foot.y + 16} className="vis-small vis-small--strong" aria-hidden="true">{building.name}</text>
          </g>
        )
      })}
    </svg>
  )
}
