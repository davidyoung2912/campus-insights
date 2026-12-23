import { useQuery } from '@tanstack/react-query'
import { getCollectionsForecast } from '../../../shared/api/endpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { dashboardQuery } from '../../../shared/widgets/logic/dashboardQuery'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { ForecastStairs } from './ForecastStairs'

const MONTHS_AHEAD = 3

/** The same stairs for one property on its drill-down. Quiet until there is a forecast; the Finance page carries the table. */
export function PropertyForecastStairs({ propertyId }: { propertyId: string }) {
  const { owner, selection } = useWorkspace()
  const filters = selection ? { ...dashboardQuery(selection), propertyId } : null
  const q = useQuery({ queryKey: queryKeys.analytics(owner, 'collections-forecast', { ...(filters ?? {}), horizon: String(MONTHS_AHEAD) }), queryFn: ({ signal }) => getCollectionsForecast(filters ?? {}, MONTHS_AHEAD, signal), enabled: filters !== null })
  return q.data ? <ForecastStairs data={q.data.data} /> : null
}
