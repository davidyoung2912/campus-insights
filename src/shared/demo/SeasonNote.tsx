import { useQuery } from '@tanstack/react-query'
import { getSeasonNotice } from '../api/seasonEndpoints'
import { Banner } from '../ui/Banner'
import { useWorkspace } from '../workspace/useWorkspace'

/** Shown on every page while a simulated season is held, so no figure it made is read as the seeded data or as a forecast. */
export function SeasonNote() {
  const { owner, user } = useWorkspace()
  const notice = useQuery({ queryKey: ['season-notice', owner.userId], queryFn: ({ signal }) => getSeasonNotice(signal), enabled: !!user, refetchInterval: 60_000 }).data?.data
  if (!notice?.held) return null
  return (
    <Banner kind="warning" title={`Simulated season: ${notice.title}, week ${notice.weekNo} of ${notice.totalWeeks}${notice.ended ? ' (ended)' : ''}`}>
      <p>Figures include the effects of choices made in this season. They show how its rules behave, not what a market would do.</p>
    </Banner>
  )
}
