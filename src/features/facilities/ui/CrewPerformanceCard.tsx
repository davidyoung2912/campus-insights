import { useQuery } from '@tanstack/react-query'
import { getCrewPerformance } from '../../../shared/api/crewEndpoints'
import { isApiError } from '../../../shared/api/errors'
import { queryKeys } from '../../../shared/api/queryKeys'
import { useSession } from '../../../shared/auth/useSession'
import { Banner } from '../../../shared/ui/Banner'
import { CrewScorecards } from '../../../shared/ui/CrewScorecards'
import { Skeleton } from '../../../shared/ui/Skeleton'

/** Campus Crew performance (CRW6), the property's side: every vendor company's measures at the properties the person can see. Read only; no worker is named. */
export function CrewPerformanceCard() {
  const userId = useSession()?.user.userId ?? ''
  const query = useQuery({ queryKey: queryKeys.work({ userId, persona: null }, 'crew-performance'), queryFn: ({ signal }) => getCrewPerformance(signal) })
  if (query.isPending) return <Skeleton height="6rem" />
  if (query.isError) return <Banner kind="danger" title="Crew performance could not load"><p>{isApiError(query.error) ? query.error.message : 'The server could not be reached.'}</p></Banner>
  return <CrewScorecards data={query.data.data} heading="Crew performance" headingId="crew-perf-h" />
}
