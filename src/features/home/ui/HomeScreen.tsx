import { useMinimumDuration } from '../../../shared/hooks/useMinimumDuration'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { Card } from '../../../shared/ui/Card'
import { House } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { PageLoading } from '../../../shared/ui/Skeleton'
import { useDashboard } from '../../../shared/widgets/hooks/useDashboard'
import { Scorecard } from '../../../shared/widgets/ui/Scorecard'
import { WinstonBriefing } from '../../../shared/winston/WinstonBriefing'
import { homeDashboardOf } from '../logic/home'
import { CockpitHome } from './CockpitHome'

/**
 * Home: the briefing. A persona whose workspace configuration names a cockpit (executive, COO) gets it; everyone else gets a short summary of who they are and what the
 * workspace holds, read from `/me` and `/workspace`.
 */
export default function HomeScreen() {
  const { user, workspace, status } = useWorkspace()
  const loading = useMinimumDuration(status.workspace === 'pending' && !workspace)
  if (loading) return (
    <>
      <PageHeader title="Home" subtext="Your briefing" icon={House} />
      <PageLoading label="Loading your workspace" />
    </>
  )
  const cockpit = homeDashboardOf(workspace)
  if (cockpit) return <CockpitHome page={cockpit} />
  const title = workspace?.workspaceTitle ?? 'Home'
  return (
    <>
      <PageHeader title={title} subtext={user ? `Signed in as ${user.displayName}` : 'Your briefing'} icon={House} />
      <div className="page">
        <WinstonBriefing />
        {user?.permissions.includes('PORTFOLIO.READ') && user.permissions.includes('LEASING.READ') && <LeasingScorecard />}
        <Card info>
          <h2>Your workspace</h2>
          <p>
            {workspace
              ? `You have ${workspace.navigation.length} ${workspace.navigation.length === 1 ? 'area' : 'areas'} available as ${workspace.activePersonaCode.replaceAll('_', ' ').toLowerCase()}.`
              : 'The workspace is not available right now.'}
          </p>
          <p className="muted">Your dashboards are under Performance. The view filters above already follow your access.</p>
        </Card>
      </div>
    </>
  )
}

/** The scorecard for a role with no cockpit of its own: the leasing and occupancy measures over its scope. */
function LeasingScorecard() {
  const { query } = useDashboard('regional')
  if (query.isError) return <Card info><p>Your scorecard could not be loaded.</p></Card>
  return query.data ? <Scorecard cards={query.data.data.kpis} /> : null
}
