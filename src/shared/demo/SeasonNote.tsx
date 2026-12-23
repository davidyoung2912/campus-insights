import { useQuery } from '@tanstack/react-query'
import { getSeasonNotice } from '../api/seasonEndpoints'
import { Banner } from '../ui/Banner'
import { useWorkspace } from '../workspace/useWorkspace'
import { madeInSeason } from './inSeason'

function useSeasonNotice() {
  const { owner, user } = useWorkspace()
  return useQuery({ queryKey: ['season-notice', owner.userId], queryFn: ({ signal }) => getSeasonNotice(signal), enabled: !!user, refetchInterval: 60_000 }).data?.data
}

/** A badge on a report, export or forecast version made while a season was held. */
export function SeasonMark({ at }: { at: string }) {
  const periods = useSeasonNotice()?.periods
  return periods && madeInSeason(at, periods) ? <span className="badge badge--warning">Simulated season</span> : null
}

/** Shown on every page while a simulated season is held, so no figure it made is read as the seeded data or as a forecast. */
export function SeasonNote() {
  const notice = useSeasonNotice()
  if (!notice?.held) return null
  return (
    <Banner kind="warning" title={`Simulated season: ${notice.title}, week ${notice.weekNo} of ${notice.totalWeeks}${notice.ended ? ' (ended)' : ''}`}>
      <p>Figures include the effects of choices made in this season. They show how its rules behave, not what a market would do.</p>
    </Banner>
  )
}
