import { useQuery } from '@tanstack/react-query'
import { getRenewalSummary, getRentRealization } from '../../../shared/api/endpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { dashboardQuery } from '../../../shared/widgets/logic/dashboardQuery'
import { renewalCards, rentCards } from '../../../shared/widgets/logic/rentalCards'
import { KpiStrip } from '../../../shared/widgets/ui/KpiStrip'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'

/**
 * Renewals and rent realization for the selected scope, beneath the leasing and regional dashboards. Two analytics reads; every figure is the server's. If a read fails the section says so
 * and the rest of the page is unaffected.
 */
export function RentalCards() {
  const { owner, selection } = useWorkspace()
  const filters = selection ? dashboardQuery(selection) : null
  const renewals = useQuery({ queryKey: queryKeys.analytics(owner, 'renewals-summary', filters ?? {}), queryFn: ({ signal }) => getRenewalSummary(filters ?? {}, signal), enabled: filters !== null })
  const rent = useQuery({ queryKey: queryKeys.analytics(owner, 'rent-realization', filters ?? {}), queryFn: ({ signal }) => getRentRealization(filters ?? {}, signal), enabled: filters !== null })
  if (!filters) return null
  const failed = renewals.isError && rent.isError
  const cards = [
    ...(renewals.data ? renewalCards(renewals.data.data, renewals.data.meta) : []),
    ...(rent.data ? rentCards(rent.data.data, rent.data.meta) : []),
  ]
  return (
    <section aria-labelledby="rental-heading" className="page__section">
      <h2 id="rental-heading">Renewals and rent</h2>
      {failed && <p role="alert">Renewals and rent could not be loaded.</p>}
      {!failed && cards.length === 0 && <p>{renewals.isPending || rent.isPending ? 'Loading renewals and rent…' : 'No renewals or rent for this scope.'}</p>}
      {cards.length > 0 && <KpiStrip cards={cards} now={Math.max(renewals.dataUpdatedAt, rent.dataUpdatedAt)} label="Renewals and rent" />}
    </section>
  )
}
