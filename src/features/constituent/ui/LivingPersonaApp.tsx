import { useContext } from 'react'
import { Route, Routes } from 'react-router'
import { TeamExploreContext } from '../../../shared/datascope/teamExplore'
import { NotFound } from '../../../shared/ui/NotFound'
import { useSession } from '../../../shared/auth/useSession'
import { getLivingHouseholdMe, getLivingTeamMe } from '../../../shared/api/constituentEndpoints'
import { LIVING_HOUSEHOLD_APP, LIVING_TEAM_APP } from '../domain/livingPersonas'
import { SignedInFrame } from './ConstituentFrame'
import { PAGE_ROUTES } from './pageRoutes'
import { pagesOf } from '../../../shared/ui/onDemand'

const teamCoordination = pagesOf(() => import('./TeamCoordination'))
const TeamAnnouncements = teamCoordination('TeamAnnouncements')
const TeamDay = teamCoordination('TeamDay')
const TeamHeadsUps = teamCoordination('TeamHeadsUps')
const TeamIncidents = teamCoordination('TeamIncidents')
const TeamNotices = teamCoordination('TeamNotices')

import '../../../styles/constituent.css'
import '../../../styles/living.css'

/** Campus Living's roommate and staff accounts: their own frame over their own relationship. Mounted only for a HOUSEHOLD or LIVING_STAFF session; the server refuses everything else. */
export default function LivingPersonaApp() {
  const session = useSession()
  const explore = useContext(TeamExploreContext)
  if (!session) return null
  const household = session.user.accessDomain === 'HOUSEHOLD'
  return (
    <Routes>
      <Route element={<SignedInFrame app={household ? LIVING_HOUSEHOLD_APP : LIVING_TEAM_APP} userId={session.user.userId} load={household ? getLivingHouseholdMe : getLivingTeamMe} />}>
        {!household && <Route path="announcements" element={<TeamAnnouncements base="/living/team" />} />}
        {!household && <Route path="day" element={<TeamDay />} />}
        {!household && <Route path="incidents" element={<TeamIncidents />} />}
        {!household && <Route path="notices" element={<TeamNotices />} />}
        {!household && <Route path="heads-ups" element={<TeamHeadsUps base="/living/team" />} />}
        {!household && <Route path="team/explore" element={explore.living} />}
        {PAGE_ROUTES}
      </Route>
      <Route path="*" element={<NotFound />} />
    </Routes>
  )
}
