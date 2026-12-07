import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { Card } from '../../../shared/ui/Card'
import { House } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { PageLoading } from '../../../shared/ui/Skeleton'

/** Home: the briefing. For now it shows who the user is and what the workspace holds, read from `/me` and `/workspace`; dashboards land in Phase 5. */
export default function HomeScreen() {
  const { user, workspace, status } = useWorkspace()
  if (status.workspace === 'pending' && !workspace) return <PageLoading label="Loading your workspace" />
  const title = workspace?.workspaceTitle ?? 'Home'
  return (
    <>
      <PageHeader title={title} subtext={user ? `Signed in as ${user.displayName}` : 'Your briefing'} icon={House} />
      <div className="page">
        <Card info>
          <h2>Your workspace</h2>
          <p>
            {workspace
              ? `You have ${workspace.navigation.length} ${workspace.navigation.length === 1 ? 'area' : 'areas'} available as ${workspace.activePersonaCode.replaceAll('_', ' ').toLowerCase()}.`
              : 'The workspace is not available right now.'}
          </p>
          <p className="muted">Dashboards, trends and rankings arrive in the next phases. The view filters above already follow your access.</p>
        </Card>
      </div>
    </>
  )
}
