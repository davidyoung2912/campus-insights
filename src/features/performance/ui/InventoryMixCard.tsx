import { lazy, Suspense } from 'react'
import { useQuery } from '@tanstack/react-query'
import { getInventoryMix } from '../../../shared/api/endpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { Card } from '../../../shared/ui/Card'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { ManagedTable } from '../../../shared/widgets/ui/ManagedTable'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { buildingPicture } from '../logic/pictures'

/** The sunburst is its own chunk (d3-hierarchy and d3-shape, ADR-013). */
const SunburstChart = lazy(() => import('../../../shared/widgets/ui/SunburstChart'))

/** One property's beds by building and floor plan: a sunburst, then the table behind it. Counts and the basis sentence are the server's. */
export function InventoryMixCard({ propertyId }: { propertyId: string }) {
  const { owner } = useWorkspace()
  const q = useQuery({ queryKey: queryKeys.analytics(owner, 'inventory-mix', { propertyId }), queryFn: ({ signal }) => getInventoryMix({ propertyId }, signal) })
  const rows = q.data?.data.rows ?? []
  const onAsk = useAskAboutMark('Beds by building')
  return (
    <section aria-labelledby="mix-heading" className="page__section">
      <h2 id="mix-heading">Beds by building and floor plan</h2>
      {q.isError && <p role="alert">The bed mix could not be loaded.</p>}
      {q.isPending && <p>Loading the bed mix…</p>}
      {q.data && rows.length === 0 && <p>No inventory is recorded for this property.</p>}
      {q.data && <Picture id="property-building" data={buildingPicture(q.data.data)} onAsk={onAsk} />}
      {rows.length > 0 && (
        <Card>
          <Suspense fallback={<p className="muted">Loading chart…</p>}>
            <SunburstChart rows={rows.map((r) => ({ group: r.buildingName, part: r.floorPlanName, value: r.beds }))} unit="COUNT" groupNoun="Buildings" partNoun="floor plans" />
          </Suspense>
          <details className="chart__data">
            <summary>View as a table</summary>
            <ManagedTable
              tableId="inventory-mix"
              title="Beds, rentable and leased"
              columns={[
                { key: 'building', label: 'Building', dataType: 'TEXT' },
                { key: 'plan', label: 'Floor plan', dataType: 'TEXT' },
                { key: 'beds', label: 'Beds', dataType: 'NUMBER' },
                { key: 'rentable', label: 'Rentable', dataType: 'NUMBER' },
                { key: 'leased', label: 'Leased', dataType: 'NUMBER' },
              ]}
              rows={rows.map((r) => ({ id: `${r.buildingCode}-${r.floorPlanCode}`, building: r.buildingName, plan: r.floorPlanName, beds: r.beds, rentable: r.rentableBeds, leased: r.leasedBeds }))}
              rowKey={(r) => String(r.id)}            />
          </details>
          <p className="muted">{q.data?.data.basis}</p>
        </Card>
      )}
    </section>
  )
}
