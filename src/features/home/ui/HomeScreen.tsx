import { IncidentStatusLines } from '../../../shared/coordination/ui/IncidentStatusLines'
import { useMinimumDuration } from '../../../shared/hooks/useMinimumDuration'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { Card } from '../../../shared/ui/Card'
import { House } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { PageLoading } from '../../../shared/ui/Skeleton'
import { WinstonBriefing } from '../../../shared/winston/WinstonBriefing'
import { homeDashboardOf } from '../logic/home'
import { CockpitHome } from './CockpitHome'
import { NewForYou } from './NewForYou'
import { QuickTasks } from './QuickTasks'
import { SinceCard } from '../../../shared/since/SinceCard'

/**
 * Home: the briefing. A persona whose workspace configuration names a cockpit gets it (every seeded role does); anyone else, or someone without the permission its page needs,
 * gets a short summary of who they are and what the workspace holds, read from `/me` and `/workspace`.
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
        <IncidentStatusLines source="/incidents/status" />
        <WinstonBriefing />
        <SinceCard />
        <QuickTasks />
        <NewForYou />
        <Card info>
          <h2>Your workspace</h2>
          <p>
            {workspace
              ? `You have ${workspace.navigation.length} ${workspace.navigation.length === 1 ? 'area' : 'areas'} available as ${workspace.activePersonaCode.replaceAll('_', ' ').toLowerCase()}.`
              : 'The workspace is not available right now.'}
          </p>
          <p className="muted">The view filters above already follow your access.</p>
        </Card>
      </div>
    </>
  )
}
