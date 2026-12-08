import { useQueryClient } from '@tanstack/react-query'
import { authProvider } from '../../../shared/auth/instance'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { Button, LinkButton } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { canAdministerData, canUseAssistant } from '../../../shared/workspace/access'
import { Images, Compass, CircleUser, Info, FileText, LogOut, Settings, ClipboardCheck, Download, FolderOpen, Users, CalendarCheck, Eye } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'

/** Me: the profile, display settings and sign-out. Metric definitions, data health and help join this page in later phases. */
export default function MeScreen() {
  const { user } = useWorkspace()
  const queryClient = useQueryClient()
  const signOut = async () => {
    await authProvider.signOut()
    queryClient.clear()
  }
  return (
    <>
      <PageHeader title="Me" subtext="Your profile and settings" icon={CircleUser} />
      <div className="page">
        <Card>
          <h2>{user?.displayName ?? 'Your account'}</h2>
          {user?.email && <p>{user.email}</p>}
          {user && user.roles.length > 0 && <p className="muted">Personas: {user.roles.map((r) => r.roleName).join(', ')}</p>}
        </Card>
        <div className="button-stack">
          <Button variant="primary" icon={LogOut} onClick={() => void signOut()}>Sign out</Button>
          <hr className="button-stack__rule" />
          {canUseAssistant(user?.permissions ?? []) && <LinkButton to="/me/winston" variant="secondary" icon={Compass}>Ask Winston</LinkButton>}
          {canAdministerData(user?.permissions ?? []) && <LinkButton to="/me/data-health" variant="secondary" icon={Info}>Data health</LinkButton>}
          {canAdministerData(user?.permissions ?? []) && <LinkButton to="/me/governance" variant="secondary" icon={Info}>Governance</LinkButton>}
          {((user?.permissions ?? []).includes('PORTFOLIO.READ') || (user?.permissions ?? []).includes('ADMIN.ACCESS')) && <LinkButton to="/me/access" variant="secondary" icon={Info}>Access</LinkButton>}
          {(user?.permissions ?? []).includes('PORTFOLIO.READ') && <LinkButton to="/me/meetings" variant="secondary" icon={Info}>Meeting packs</LinkButton>}
          <LinkButton to="/welcome" variant="secondary" icon={Info}>Your role introduction</LinkButton>
          <LinkButton to="/me/glossary" variant="secondary" icon={Info}>Glossary and assumptions</LinkButton>
          <LinkButton to="/reviews" variant="secondary" icon={ClipboardCheck}>Reviews</LinkButton>
          <LinkButton to="/me/reports" variant="secondary" icon={FileText}>Reports and views</LinkButton>
          <LinkButton to="/me/snapshots" variant="secondary" icon={Images}>Snapshots</LinkButton>
          <LinkButton to="/me/exports" variant="secondary" icon={Download}>Export centre</LinkButton>
          <LinkButton to="/me/collections" variant="secondary" icon={FolderOpen}>Collections</LinkButton>
          {(user?.permissions ?? []).includes('PORTFOLIO.READ') && (
            <>
              <LinkButton to="/me/team" variant="secondary" icon={Users}>Team page</LinkButton>
              <LinkButton to="/me/weekly" variant="secondary" icon={CalendarCheck}>Weekly review</LinkButton>
              <LinkButton to="/me/decisions" variant="secondary" icon={ClipboardCheck}>Decision register</LinkButton>
              <LinkButton to="/me/following" variant="secondary" icon={Eye}>Following</LinkButton>
            </>
          )}
          <LinkButton to="/me/settings" variant="secondary" icon={Settings}>Display settings</LinkButton>
        </div>
      </div>
    </>
  )
}
