import { updateAction } from '../../../shared/api/endpoints'
import { createElement, useState } from 'react'
import { Link, useLocation, useNavigate, useSearchParams } from 'react-router'
import { useActions, useExceptions, useWorkMutation } from '../hooks/useWork'
import { ACTION_VIEWS, actionViewFrom, applyActionView, type ActionViewKey } from '../logic/workRules'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { TrendingUp, FlaskConical, ClipboardCheck, CalendarDays, ListChecks, Plus, TriangleAlert, Bell, CircleUser, Layers, AlarmClock, Ban, CircleCheck, ThumbsUp, type LucideIcon, ListPlus, ArrowLeftRight, BookOpen, Grid3x3, Inbox, FolderOpen, CalendarCheck, Megaphone, MapPin, Radar, RefreshCw, StickyNote, Siren, Gavel, Handshake, Workflow, Gauge, Target } from '../../../shared/ui/icons'
import { FileDownload } from '../../../shared/ui/FileDownload'
import { getActionCalendar } from '../../../shared/api/reviewEndpoints'
import { RelatedPages } from '../../../shared/property/RelatedPages'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { readDraftException } from '../../../shared/winston/draftState'
import { hasOutcomeCheck } from '../../../shared/widgets/logic/recommendation'
import { WinstonBriefing } from '../../../shared/winston/WinstonBriefing'
import { NotificationList } from '../../../shared/notifications/NotificationList'
import { InboxSection } from './InboxSection'
import { CasesSection } from './CasesSection'
import { ExceptionRow } from './ExceptionRow'
import { TeamQueue } from './TeamQueue'
import { NewActionDialog } from './NewActionDialog'
import { RollOutDialog } from './RollOutDialog'
import { NewExceptionDialog } from './NewExceptionDialog'
import { ActionRow, QueryGate } from './WorkParts'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { actionLanes } from '../logic/pictures'

const TAB_ICONS: Record<Tab, LucideIcon> = { inbox: Inbox, cases: FolderOpen, actions: ListChecks, exceptions: TriangleAlert, notifications: Bell }
const ACTION_VIEW_ICONS: Record<ActionViewKey, LucideIcon> = { mine: CircleUser, property: Layers, overdue: AlarmClock, blocked: Ban, done: CircleCheck }

type Tab = 'inbox' | 'cases' | 'actions' | 'exceptions' | 'notifications'
const TABS: readonly { key: Tab; label: string }[] = [
  { key: 'inbox', label: 'Inbox' },
  { key: 'cases', label: 'Cases' },
  { key: 'actions', label: 'Actions' },
  { key: 'exceptions', label: 'Exceptions' },
  { key: 'notifications', label: 'Notifications' },
]

/** The measure a drafted step re-measures (Phase 27 C6). Only well-formed codes are kept; anything else means no watch is offered. */
const readWatch = (metric: unknown, playbook: unknown) =>
  typeof metric === 'string' && /^[A-Z]{2,4}-\d{3}$/.test(metric) && hasOutcomeCheck(metric)
    ? { metricCode: metric, playbookCode: typeof playbook === 'string' && /^[A-Z0-9_]{1,40}$/.test(playbook) ? playbook : undefined }
    : undefined

const readDraft = ({ key, state }: { key: string; state: unknown }) => {
  const { draftAction: title, newAction, draftDetails, draftDue, draftMetric, draftPlaybook } = (state ?? {}) as { draftAction?: unknown; newAction?: unknown; draftDetails?: unknown; draftDue?: unknown; draftMetric?: unknown; draftPlaybook?: unknown }
  // A recommended step (Phase 27 C5) also brings the evidence text and a due date. Both are only a starting point for the form.
  return {
    key, title: typeof title === 'string' && title.trim() ? title.slice(0, 200) : undefined, exception: readDraftException(state), blank: newAction === true,
    details: typeof draftDetails === 'string' && draftDetails.trim() ? draftDetails.slice(0, 2000) : undefined,
    due: typeof draftDue === 'string' && /^\d{4}-\d{2}-\d{2}$/.test(draftDue) ? draftDue : undefined,
    watch: readWatch(draftMetric, draftPlaybook),
  }
}

/**
 * Work: actions and follow-ups, exceptions, and in-app notifications. A phone-first list with one tap into a record; changes happen on the record.
 * Writes need a connection (there is no offline queue), and who may change what is the server's decision.
 */
export default function WorkScreen() {
  const [params] = useSearchParams()
  const asked = TABS.find((t) => t.key === params.get('tab'))?.key
  const view = actionViewFrom(params.get('view'))
  // A drafted title can arrive from Ask Winston in router state, or an empty form from a quick task: open the dialog, once. The person still reviews and saves.
  const location = useLocation()
  // It can arrive while this screen is already open (the tool drawer sits beside it), so each new visit is read.
  const [draft, setDraft] = useState(() => readDraft(location))
  const { title: draftTitle, exception: draftException } = draft
  const [creating, setCreating] = useState(draftTitle !== undefined || draftException !== undefined || draft.blank)
  const [playbook, setPlaybook] = useState(false)
  if (draft.key !== location.key) {
    const next = readDraft(location)
    if (next.title !== undefined || next.exception !== undefined || next.blank) {
      setDraft(next)
      setCreating(true)
    } else setDraft({ ...draft, key: location.key })
  }
  const [raising, setRaising] = useState(false)
  // The inbox answers first. A link to an action view, or a drafted step, still opens the actions.
  const tab: Tab = asked ?? (params.has('view') || draftTitle !== undefined || draftException !== undefined || draft.blank ? 'actions' : 'inbox')
  const navigate = useNavigate()
  return (
    <>
      <PageHeader title="Work" subtext="Actions, exceptions and follow-ups" icon={ListChecks} />
      <div className="page">
        <RelatedPages pages={[
          { to: '/work/day', label: 'The day', icon: CalendarCheck, permission: 'PORTFOLIO.READ' },
          { to: '/work/ahead', label: 'Ahead', icon: Radar, permission: 'PORTFOLIO.READ' },
          { to: '/work/cycles', label: 'Cycles', icon: RefreshCw, permission: 'PORTFOLIO.READ' },
          { to: '/work/commentary', label: 'Commentary', icon: StickyNote, permission: 'PORTFOLIO.READ' },
          { to: '/work/field', label: 'Field checks', icon: ClipboardCheck, permission: 'OPERATIONS.READ' },
          { to: '/planners', label: 'Planners', icon: Workflow, permission: 'OPERATIONS.READ' },
          { to: '/process', label: 'Where time goes', icon: Gauge, permission: 'OPERATIONS.READ' },
          { to: '/value', label: 'Value record', icon: Target, permission: 'PORTFOLIO.READ' },
          { to: '/work/automations', label: 'Automations', icon: Workflow, permission: 'ACTIONS.WRITE' },
          { to: '/predictions', label: 'Predictions', icon: TrendingUp, permission: 'PORTFOLIO.READ' },
          { to: '/season', label: 'Season', icon: FlaskConical, permission: 'SEASON.PLAY' },
          { to: '/work/incidents', label: 'Incidents', icon: Siren, permission: 'PORTFOLIO.READ' },
          { to: '/work/notices', label: 'Resident notices', icon: Bell, permission: 'RESIDENTCOMMS.READ' },
          { to: '/work/announcements', label: 'Announcements', icon: Megaphone, permission: 'PORTFOLIO.READ' },
          { to: '/work/handovers', label: 'Handovers', icon: ArrowLeftRight, permission: 'PORTFOLIO.READ' },
          { to: '/work/answers', label: 'How we do this', icon: BookOpen, permission: 'PORTFOLIO.READ' },
          { to: '/work/roll-outs', label: 'Roll-outs', icon: Grid3x3, permission: 'PORTFOLIO.READ' },
          { to: '/work/places', label: 'Places', icon: MapPin, permission: 'PORTFOLIO.READ' },
          { to: '/work/decision-requests', label: 'Decisions', icon: Gavel, permission: 'PORTFOLIO.READ' },
          { to: '/work/shared-outside', label: 'Shared outside', icon: Handshake, permission: 'PORTFOLIO.READ' },
          { to: '/work/approvals', label: 'Waiting for my approval', icon: ThumbsUp, permission: 'PORTFOLIO.READ' },
        ]} />
        <TeamQueue />
        <nav aria-label="Work sections" className="subnav">
          {TABS.map((t) => <Link key={t.key} to={`/work?tab=${t.key}`} replace aria-current={t.key === tab ? 'page' : undefined} className="subnav__link">{createElement(TAB_ICONS[t.key], { 'aria-hidden': true, focusable: 'false', className: 'btn__icon' })}{t.label}</Link>)}
        </nav>
        {tab === 'inbox' && <InboxSection />}
        {tab === 'cases' && <CasesSection />}
        {tab === 'actions' && (
          <>
            <div className="work-toolbar">
              <nav aria-label="Action views" className="subnav">
                {ACTION_VIEWS.map((v) => <Link key={v.key} to={`/work?tab=actions&view=${v.key}`} replace aria-current={v.key === view.key ? 'page' : undefined} className="subnav__link">{createElement(ACTION_VIEW_ICONS[v.key], { 'aria-hidden': true, focusable: 'false', className: 'btn__icon' })}{v.label}</Link>)}
              </nav>
              <Button icon={Plus} onClick={() => setCreating(true)}>New action</Button>
              <Button icon={ListPlus} variant="secondary" onClick={() => setPlaybook(true)}>Several properties</Button>
            </div>
            <ActionList assignedToMe={view.assignedToMe} view={view.key} />
            <div className="work-actions"><FileDownload icon={CalendarDays} label="Add my due dates to a calendar" fileName="my-actions.ics" fetchFile={getActionCalendar} /></div>
            {/* After the list: the views above filter the actions, so the actions come straight under them. */}
            <WinstonBriefing inbox />
          </>
        )}
        {tab === 'exceptions' && (
          <>
            <div className="work-toolbar"><Button icon={Plus} onClick={() => setRaising(true)}>Raise exception</Button></div>
            <ExceptionList />
          </>
        )}
        {tab === 'notifications' && <NotificationList />}
        {raising && <NewExceptionDialog onClose={() => setRaising(false)} onCreated={(x) => { setRaising(false); void navigate(`/work/exceptions/${x.exceptionId}`) }} />}
        {playbook && <RollOutDialog onClose={() => setPlaybook(false)} onCreated={(rollOutId) => void navigate(`/work/roll-outs/${rollOutId}`)} />}
        {creating && <NewActionDialog draftTitle={draftTitle} draftDetails={draft.details} draftDue={draft.due} watch={draft.watch} fromException={draftException} onClose={() => setCreating(false)} onCreated={(a) => { setCreating(false); void navigate(`/work/actions/${a.actionId}`) }} />}
      </div>
    </>
  )
}

function ActionList({ assignedToMe, view }: { assignedToMe: boolean; view: (typeof ACTION_VIEWS)[number]['key'] }) {
  const query = useActions(assignedToMe)
  const complete = useWorkMutation((id: string) => updateAction(id, { statusCode: 'COMPLETED' }))
  const onAsk = useAskAboutMark('Actions')
  const gate = <QueryGate query={query} label="actions" />
  if (query.isPending || query.isError) return gate
  const rows = applyActionView(view, query.data.data.items)
  if (rows.length === 0) return <Card info><p>Nothing here. Actions that match this view will appear when they exist.</p></Card>
  return (
    <>
      {complete.isError && <p role="alert" className="field__error">That action was not completed. Open it to see why.</p>}
      <Picture id="work-actions" data={actionLanes(rows)} onAsk={onAsk} />
      <section className="item-list"><ul>{rows.map((a) => <ActionRow key={a.actionId} a={a} onComplete={assignedToMe ? () => complete.mutate(a.actionId) : undefined} />)}</ul></section>
      {query.data.data.page.hasMore && <p className="muted">Showing the first {query.data.data.items.length}. Narrow the property above to see others.</p>}
    </>
  )
}

function ExceptionList() {
  const query = useExceptions()
  if (query.isPending || query.isError) return <QueryGate query={query} label="exceptions" />
  const rows = query.data.data.items
  if (rows.length === 0) return <Card info><p>No exceptions in your scope.</p></Card>
  return <section className="item-list"><ul>{rows.map((e) => <ExceptionRow key={e.exceptionId} e={e} now={query.dataUpdatedAt} />)}</ul></section>
}
