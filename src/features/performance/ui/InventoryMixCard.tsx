import { lazy, Suspense } from 'react'
import { useQuery } from '@tanstack/react-query'
import { getInventoryMix } from '../../../shared/api/endpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { Card } from '../../../shared/ui/Card'
import { formatValue } from '../../../shared/widgets/logic/format'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { TableWrap } from '../../../shared/ui/TableWrap'

/** The sunburst is its own chunk (d3-hierarchy and d3-shape, ADR-013). */
const SunburstChart = lazy(() => import('../../../shared/widgets/ui/SunburstChart'))

/** One property's beds by building and floor plan: a sunburst, then the table behind it. Counts and the basis sentence are the server's. */
export function InventoryMixCard({ propertyId }: { propertyId: string }) {
  const { owner } = useWorkspace()
  const q = useQuery({ queryKey: queryKeys.analytics(owner, 'inventory-mix', { propertyId }), queryFn: ({ signal }) => getInventoryMix({ propertyId }, signal) })
  const rows = q.data?.data.rows ?? []
  return (
    <section aria-labelledby="mix-heading" className="page__section">
      <h2 id="mix-heading">Beds by building and floor plan</h2>
      {q.isError && <p role="alert">The bed mix could not be loaded.</p>}
      {q.isPending && <p>Loading the bed mix…</p>}
      {q.data && rows.length === 0 && <p>No inventory is recorded for this property.</p>}
      {rows.length > 0 && (
        <Card>
          <Suspense fallback={<p className="muted">Loading chart…</p>}>
            <SunburstChart rows={rows.map((r) => ({ group: r.buildingName, part: r.floorPlanName, value: r.beds }))} unit="COUNT" groupNoun="Buildings" partNoun="floor plans" />
          </Suspense>
          <details className="chart__data">
            <summary>View as a table</summary>
            <TableWrap>
              <table className="table">
                <thead><tr><th scope="col">Building</th><th scope="col">Floor plan</th><th scope="col" className="num">Beds</th><th scope="col" className="num">Rentable</th><th scope="col" className="num">Leased</th></tr></thead>
                <tbody>
                  {rows.map((r) => <tr key={`${r.buildingCode}-${r.floorPlanCode}`}><td>{r.buildingName}</td><td>{r.floorPlanName}</td><td className="num">{formatValue(r.beds, 'COUNT')}</td><td className="num">{formatValue(r.rentableBeds, 'COUNT')}</td><td className="num">{formatValue(r.leasedBeds, 'COUNT')}</td></tr>)}
                </tbody>
              </table>
            </TableWrap>
          </details>
          <p className="muted">{q.data?.data.basis}</p>
        </Card>
      )}
    </section>
  )
}
