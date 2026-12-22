import { useQueryClient } from '@tanstack/react-query'
import { useNavigate } from 'react-router'
import { authProvider } from '../../../shared/auth/instance'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { Button } from '../../../shared/ui/Button'
import { LinkList, type LinkItem } from '../../../shared/ui/LinkList'
import { Card } from '../../../shared/ui/Card'
import { canAdministerData, canUseAssistant } from '../../../shared/workspace/access'
import { Images, Compass, CircleUser, Database, BookOpen, FileText, LogOut, Settings, ClipboardCheck, Download, FolderOpen, Users, CalendarCheck, CalendarDays, Eye, KeyRound, ShieldCheck, Bell, MessageSquare } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'

/** Me: the profile, display settings and sign-out. Metric definitions, data health and help join this page in later phases. */
export default function MeScreen() {
  const { user } = useWorkspace()
  const queryClient = useQueryClient()
  const navigate = useNavigate()
  const signOut = async () => {
    await authProvider.signOut()
    queryClient.clear()
    void navigate('/sign-in')
  }
  const perms = user?.permissions ?? []
  const has = (p: string) => perms.includes(p)
  const links: (LinkItem | false)[] = [
    canUseAssistant(perms) && { code: 'winston', to: '/me/winston', label: 'Ask Winston', icon: Compass, text: 'Ask about the numbers you can see. Winston shows his workings and points you to what to do next.' },
    canAdministerData(perms) && { code: 'data-health', to: '/me/data-health', label: 'Data health', icon: Database, text: 'Freshness, quality and certification of the data behind every figure.' },
    canAdministerData(perms) && { code: 'governance', to: '/me/governance', label: 'Governance', icon: ShieldCheck, text: 'Who owns, reviews and defines the data.' },
    (has('PORTFOLIO.READ') || has('ADMIN.ACCESS')) && { code: 'access', to: '/me/access', label: 'Access', icon: KeyRound, text: 'Temporary access, access review and the four access domains.' },
    has('PORTFOLIO.READ') && { code: 'meetings', to: '/me/meetings', label: 'Meeting packs', icon: CalendarDays, text: 'Recurring agendas of live views for your regular meetings.' },
    { code: 'welcome', to: '/welcome', label: 'Your role introduction', icon: BookOpen, text: 'What your role is for, what you are responsible for and where to start.' },
    { code: 'glossary', to: '/me/glossary', label: 'Glossary and assumptions', icon: BookOpen, text: 'What the terms mean and what is assumed in the figures.' },
    { code: 'reviews', to: '/reviews', label: 'Reviews', icon: ClipboardCheck, text: 'Look into an area, such as contracts, utilities or risk, and act on what you find.' },
    { code: 'reports', to: '/me/reports', label: 'Reports and views', icon: FileText, text: 'Saved views, exports and report approvals.' },
    { code: 'snapshots', to: '/me/snapshots', label: 'Snapshots', icon: Images, text: 'Figures kept as they were on the day, to share or compare later.' },
    { code: 'exports', to: '/me/exports', label: 'Export centre', icon: Download, text: 'Files, printable packs and calendars.' },
    { code: 'collections', to: '/me/collections', label: 'Collections', icon: FolderOpen, text: 'Pages gathered for a topic, and shared views.' },
    has('PORTFOLIO.READ') && { code: 'responsibilities', to: '/me/responsibilities', label: 'Responsibilities', icon: Users, text: 'Who answers for each duty, and where nobody does.' },
    has('PORTFOLIO.READ') && { code: 'notices', to: '/me/notices', label: 'Notices and cover', icon: Bell, text: 'What reaches you, quiet hours and who covers while you are away.' },
    (has('PORTFOLIO.READ') || has('ADMIN.ACCESS')) && { code: 'slack', to: '/me/slack', label: 'Slack (simulated)', icon: MessageSquare, text: 'Connect your pretend account and act on cards. Nothing is sent.' },
    has('PORTFOLIO.READ') && { code: 'team', to: '/me/team', label: 'Team page', icon: Users, text: 'Open work, notes and recent decisions for your team.' },
    has('PORTFOLIO.READ') && { code: 'weekly', to: '/me/weekly', label: 'Weekly review', icon: CalendarCheck, text: 'The week on one page.' },
    has('PORTFOLIO.READ') && { code: 'decisions', to: '/me/decisions', label: 'Decision register', icon: ClipboardCheck, text: 'What was decided, by whom and when.' },
    has('PORTFOLIO.READ') && { code: 'following', to: '/me/following', label: 'Following', icon: Eye, text: 'Be told when something you follow changes.' },
    { code: 'settings', to: '/me/settings', label: 'Display settings', icon: Settings, text: 'Text size, colours and motion on this device.' },
  ]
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
        </div>
        <LinkList listKey="me" label="Your pages" items={links} />
      </div>
    </>
  )
}
