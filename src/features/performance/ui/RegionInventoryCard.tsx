import { lazy, Suspense } from 'react'
import { useQuery } from '@tanstack/react-query'
import { getInventoryRegions } from '../../../shared/api/endpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { Card } from '../../../shared/ui/Card'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { ManagedTable } from '../../../shared/widgets/ui/ManagedTable'

/** The sunburst is its own chunk (d3-hierarchy and d3-shape, ADR-013). */
const SunburstChart = lazy(() => import('../../../shared/widgets/ui/SunburstChart'))

/** Beds by region and floor plan over the filtered scope: a sunburst, then the table behind it. Counts and the basis sentence are the server's. */
export function RegionInventoryCard({ filters }: { filters: Record<string, string> }) {
  const { owner } = useWorkspace()
  const q = useQuery({ queryKey: queryKeys.analytics(owner, 'inventory-regions', filters), queryFn: ({ signal }) => getInventoryRegions(filters, signal) })
  const rows = q.data?.data.rows ?? []
  return (
    <section aria-labelledby="region-mix-heading" className="page__section">
      <h2 id="region-mix-heading">Beds by region and floor plan</h2>
      {q.isError && <p role="alert">The bed mix could not be loaded.</p>}
      {q.isPending && <p>Loading the bed mix…</p>}
      {q.data && rows.length === 0 && <p>No inventory is recorded in this scope.</p>}
      {rows.length > 0 && (
        <Card>
          <Suspense fallback={<p className="muted">Loading chart…</p>}>
            <SunburstChart rows={rows.map((r) => ({ group: r.regionName, part: r.floorPlanName, value: r.beds }))} unit="COUNT" groupNoun="Regions" partNoun="floor plans" />
          </Suspense>
          <details className="chart__data">
            <summary>View as a table</summary>
            <ManagedTable
              tableId="inventory-regions"
              title="Beds by region and floor plan"
              columns={[
                { key: 'region', label: 'Region', dataType: 'TEXT' },
                { key: 'plan', label: 'Floor plan', dataType: 'TEXT' },
                { key: 'beds', label: 'Beds', dataType: 'NUMBER' },
              ]}
              rows={rows.map((r) => ({ id: `${r.regionName}-${r.floorPlanName}`, region: r.regionName, plan: r.floorPlanName, beds: r.beds }))}
              rowKey={(r) => String(r.id)}
            />
          </details>
          <p className="muted">{q.data?.data.basis}</p>
        </Card>
      )}
    </section>
  )
}
