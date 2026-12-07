import { useQuery } from '@tanstack/react-query'
import { getForecastQuality } from '../../../shared/api/endpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { dashboardQuery } from '../../../shared/widgets/logic/dashboardQuery'
import { forecastCards } from '../../../shared/widgets/logic/rentalCards'
import { KpiStrip } from '../../../shared/widgets/ui/KpiStrip'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'

/** Expense run rate and forecast accuracy, bias and actualized share for the selected scope. Every figure and the basis sentence are the server's. */
export function ForecastQualityCards() {
  const { owner, selection } = useWorkspace()
  const filters = selection ? dashboardQuery(selection) : null
  const q = useQuery({ queryKey: queryKeys.analytics(owner, 'forecast-quality', filters ?? {}), queryFn: ({ signal }) => getForecastQuality(filters ?? {}, signal), enabled: filters !== null })
  if (!filters) return null
  return (
    <section aria-labelledby="forecast-quality-heading" className="page__section">
      <h2 id="forecast-quality-heading">Forecast quality</h2>
      {q.isError && <p role="alert">Forecast quality could not be loaded.</p>}
      {q.isPending && <p>Loading forecast quality…</p>}
      {q.data && <KpiStrip cards={forecastCards(q.data.data, q.data.meta)} now={q.dataUpdatedAt} label="Forecast quality" />}
      {q.data && <p className="muted">{q.data.data.runRateMethod} {q.data.data.forecastBasis}</p>}
    </section>
  )
}
