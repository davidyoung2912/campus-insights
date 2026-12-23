import { useQuery } from '@tanstack/react-query'
import { getOwnCrewPerformance } from '../../../shared/api/crewEndpoints'
import { isApiError } from '../../../shared/api/errors'
import { queryKeys } from '../../../shared/api/queryKeys'
import { useSession } from '../../../shared/auth/useSession'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useHelpAboutPictures } from '../../../shared/visual/ui/useHelpAboutPictures'
import { rateBarsPicture } from '../domain/crewMorePictures'
import { Banner } from '../../../shared/ui/Banner'
import { CrewScorecards } from '../../../shared/ui/CrewScorecards'
import { Skeleton } from '../../../shared/ui/Skeleton'

/** Me, for an administrator, dispatcher or supervisor of a vendor company: the company's own measures (CRW6). No other company is ever in the response. */
export function CrewOwnPerformance({ relationshipId }: { relationshipId: string | undefined }) {
  const userId = useSession()?.user.userId ?? ''
  const ask = useHelpAboutPictures()
  const query = useQuery({
    queryKey: [...queryKeys.constituent({ userId, persona: null }, 'crew'), 'performance', relationshipId ?? ''],
    queryFn: ({ signal }) => getOwnCrewPerformance(relationshipId, signal),
  })
  if (query.isPending) return <Skeleton height="6rem" />
  if (query.isError) return <Banner kind="warning" title="Your performance could not load"><p>{isApiError(query.error) ? query.error.message : 'The server could not be reached.'}</p></Banner>
  return (
    <>
      <Picture id="crew-rates" data={rateBarsPicture(query.data.data.overall)} points={[]} onAsk={ask} />
      <CrewScorecards data={query.data.data} heading="Your performance" headingId="crew-own-perf-h" />
    </>
  )
}
