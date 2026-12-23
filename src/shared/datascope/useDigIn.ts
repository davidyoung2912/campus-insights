import { useQuery } from '@tanstack/react-query'
import { getDataScopeDatasets } from '../api/dataScopeEndpoints'
import { queryKeys } from '../api/queryKeys'
import { useWorkspace } from '../workspace/useWorkspace'
import { digInAddress, type DigPlace } from './digIn'

/** The address builder for this person. It answers null until the catalogue is in, and always for someone without DataScope. */
export function useDigIn(): (metricCode: string | null | undefined, place: DigPlace) => string | null {
  const { user, owner } = useWorkspace()
  const catalogue = useQuery({
    queryKey: queryKeys.team(owner, 'datascope-datasets'),
    queryFn: ({ signal }) => getDataScopeDatasets(signal),
    enabled: user?.permissions.includes('DATASCOPE.USE') ?? false,
    staleTime: 5 * 60_000,
  })
  const answer = catalogue.data
  return (metricCode, place) => (answer ? digInAddress(answer.data.datasets, metricCode, place, answer.meta?.asOfUtc) : null)
}
