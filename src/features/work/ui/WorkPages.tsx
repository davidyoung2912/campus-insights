import { useQuery } from '@tanstack/react-query'
import { getApprovals } from '../../../shared/api/expansionEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { LinkButton } from '../../../shared/ui/Button'
import { ArrowLeftRight, Bell, BookOpen, CalendarCheck, ClipboardCheck, FlaskConical, Gauge, Gavel, Grid3x3, Handshake, LayoutGrid, MapPin, Megaphone, Radar, RefreshCw, Siren, StickyNote, Target, ThumbsUp, TrendingUp, Workflow, type LucideIcon } from '../../../shared/ui/icons'
import { PhoneMenu } from '../../../shared/ui/PhoneMenu'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'

interface WorkPage { to: string; label: string; icon: LucideIcon; permission: string }

/** The other pages of Work, by what a person is doing when they want one. */
const GROUPS: readonly { title: string; pages: readonly WorkPage[] }[] = [
  { title: 'Plan', pages: [
    { to: '/work/day', label: 'The day', icon: CalendarCheck, permission: 'PORTFOLIO.READ' },
    { to: '/work/ahead', label: 'Ahead', icon: Radar, permission: 'PORTFOLIO.READ' },
    { to: '/work/cycles', label: 'Cycles', icon: RefreshCw, permission: 'PORTFOLIO.READ' },
    { to: '/planners', label: 'Planners', icon: Workflow, permission: 'OPERATIONS.READ' },
    { to: '/predictions', label: 'Predictions', icon: TrendingUp, permission: 'PORTFOLIO.READ' },
    { to: '/season', label: 'Season', icon: FlaskConical, permission: 'SEASON.PLAY' },
  ] },
  { title: 'Coordinate', pages: [
    { to: '/work/incidents', label: 'Incidents', icon: Siren, permission: 'PORTFOLIO.READ' },
    { to: '/work/field', label: 'Field checks', icon: ClipboardCheck, permission: 'OPERATIONS.READ' },
    { to: '/work/announcements', label: 'Announcements', icon: Megaphone, permission: 'PORTFOLIO.READ' },
    { to: '/work/notices', label: 'Resident notices', icon: Bell, permission: 'RESIDENTCOMMS.READ' },
    { to: '/work/handovers', label: 'Handovers', icon: ArrowLeftRight, permission: 'PORTFOLIO.READ' },
    { to: '/work/places', label: 'Places', icon: MapPin, permission: 'PORTFOLIO.READ' },
    { to: '/work/shared-outside', label: 'Shared outside', icon: Handshake, permission: 'PORTFOLIO.READ' },
  ] },
  { title: 'Decide', pages: [
    { to: '/work/approvals', label: 'Waiting for my approval', icon: ThumbsUp, permission: 'PORTFOLIO.READ' },
    { to: '/work/decision-requests', label: 'Decisions', icon: Gavel, permission: 'PORTFOLIO.READ' },
  ] },
  { title: 'Improve', pages: [
    { to: '/work/commentary', label: 'Commentary', icon: StickyNote, permission: 'PORTFOLIO.READ' },
    { to: '/value', label: 'Value record', icon: Target, permission: 'PORTFOLIO.READ' },
    { to: '/process', label: 'Where time goes', icon: Gauge, permission: 'OPERATIONS.READ' },
    { to: '/work/automations', label: 'Automations', icon: Workflow, permission: 'ACTIONS.WRITE' },
    { to: '/work/answers', label: 'How we do this', icon: BookOpen, permission: 'PORTFOLIO.READ' },
    { to: '/work/roll-outs', label: 'Roll-outs', icon: Grid3x3, permission: 'PORTFOLIO.READ' },
  ] },
]

/** One button for the pages beside Work's own sections. A page the person cannot open is not offered; the server still decides. */
export function WorkPages() {
  const { user, owner } = useWorkspace()
  const has = (permission: string) => user?.permissions.includes(permission) === true
  const groups = GROUPS.map((g) => ({ ...g, pages: g.pages.filter((p) => has(p.permission)) })).filter((g) => g.pages.length > 0)
  // Said on the folded button, so something waiting is not hidden by the fold.
  const approvals = useQuery({ queryKey: queryKeys.work(owner, 'approvals'), queryFn: ({ signal }) => getApprovals(signal), enabled: has('PORTFOLIO.READ') })
  const waiting = approvals.data?.data.items.length ?? 0
  if (groups.length === 0) return null
  return (
    <div className="work-actions">
      <PhoneMenu always label="Pages" current="More in Work" icon={LayoutGrid} extra={waiting > 0 ? <span className="badge badge--info">{waiting} to approve</span> : undefined}>
        <div className="work-pages">
          {groups.map((g) => (
            <section key={g.title} aria-label={g.title}>
              <h2>{g.title}</h2>
              <div className="work-actions">{g.pages.map((p) => <LinkButton key={p.to} icon={p.icon} variant="secondary" to={p.to}>{p.label}</LinkButton>)}</div>
            </section>
          ))}
        </div>
      </PhoneMenu>
    </div>
  )
}
