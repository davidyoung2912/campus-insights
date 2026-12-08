import { createElement, useState } from 'react'
import { Link, useLocation, useNavigate, useSearchParams } from 'react-router'
import { useActions, useExceptions } from '../hooks/useWork'
import { ACTION_VIEWS, actionViewFrom, applyActionView, type ActionViewKey } from '../logic/workRules'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { ListChecks, Plus, TriangleAlert, Bell, CircleUser, Layers, AlarmClock, Ban, CircleCheck, ThumbsUp, type LucideIcon } from '../../../shared/ui/icons'
import { RelatedPages } from '../../../shared/property/RelatedPages'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { readDraftException } from '../../../shared/winston/draftState'
import { WinstonBriefing } from '../../../shared/winston/WinstonBriefing'
import { NotificationList } from '../../../shared/notifications/NotificationList'
import { ExceptionRow } from './ExceptionRow'
import { TeamQueue } from './TeamQueue'
import { NewActionDialog } from './NewActionDialog'
import { NewExceptionDialog } from './NewExceptionDialog'
import { ActionRow, QueryGate } from './WorkParts'

const TAB_ICONS: Record<Tab, LucideIcon> = { actions: ListChecks, exceptions: TriangleAlert, notifications: Bell }
const ACTION_VIEW_ICONS: Record<ActionViewKey, LucideIcon> = { mine: CircleUser, property: Layers, overdue: AlarmClock, blocked: Ban, done: CircleCheck }

type Tab = 'actions' | 'exceptions' | 'notifications'
const TABS: readonly { key: Tab; label: string }[] = [
  { key: 'actions', label: 'Actions' },
  { key: 'exceptions', label: 'Exceptions' },
  { key: 'notifications', label: 'Notifications' },
]

const readDraft = ({ key, state }: { key: string; state: unknown }) => {
  const { draftAction: title, newAction } = (state ?? {}) as { draftAction?: unknown; newAction?: unknown }
  return { key, title: typeof title === 'string' && title.trim() ? title.slice(0, 200) : undefined, exception: readDraftException(state), blank: newAction === true }
}

/**
 * Work: actions and follow-ups, exceptions, and in-app notifications. A phone-first list with one tap into a record; changes happen on the record.
 * Writes need a connection (there is no offline queue), and who may change what is the server's decision.
 */
export default function WorkScreen() {
  const [params] = useSearchParams()
  const tab = TABS.find((t) => t.key === params.get('tab'))?.key ?? 'actions'
  const view = actionViewFrom(params.get('view'))
  // A drafted title can arrive from Ask Winston in router state, or an empty form from a quick task: open the dialog, once. The person still reviews and saves.
  const location = useLocation()
  // It can arrive while this screen is already open (the tool drawer sits beside it), so each new visit is read.
  const [draft, setDraft] = useState(() => readDraft(location))
  const { title: draftTitle, exception: draftException } = draft
  const [creating, setCreating] = useState(draftTitle !== undefined || draftException !== undefined || draft.blank)
  if (draft.key !== location.key) {
    const next = readDraft(location)
    if (next.title !== undefined || next.exception !== undefined || next.blank) {
      setDraft(next)
      setCreating(true)
    } else setDraft({ ...draft, key: location.key })
  }
  const [raising, setRaising] = useState(false)
  const navigate = useNavigate()
  return (
    <>
      <PageHeader title="Work" subtext="Actions, exceptions and follow-ups" icon={ListChecks} />
      <div className="page">
        <RelatedPages pages={[{ to: '/work/approvals', label: 'Waiting for my approval', icon: ThumbsUp, permission: 'PORTFOLIO.READ' }]} />
        <TeamQueue />
        <nav aria-label="Work sections" className="subnav">
          {TABS.map((t) => <Link key={t.key} to={`/work?tab=${t.key}`} replace aria-current={t.key === tab ? 'page' : undefined} className="subnav__link">{createElement(TAB_ICONS[t.key], { 'aria-hidden': true, focusable: 'false', className: 'btn__icon' })}{t.label}</Link>)}
        </nav>
        {tab === 'actions' && (
          <>
            <div className="work-toolbar">
              <nav aria-label="Action views" className="subnav">
                {ACTION_VIEWS.map((v) => <Link key={v.key} to={`/work?tab=actions&view=${v.key}`} replace aria-current={v.key === view.key ? 'page' : undefined} className="subnav__link">{createElement(ACTION_VIEW_ICONS[v.key], { 'aria-hidden': true, focusable: 'false', className: 'btn__icon' })}{v.label}</Link>)}
              </nav>
              <Button icon={Plus} onClick={() => setCreating(true)}>New action</Button>
            </div>
            <ActionList assignedToMe={view.assignedToMe} view={view.key} />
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
        {creating && <NewActionDialog draftTitle={draftTitle} fromException={draftException} onClose={() => setCreating(false)} onCreated={(a) => { setCreating(false); void navigate(`/work/actions/${a.actionId}`) }} />}
      </div>
    </>
  )
}

function ActionList({ assignedToMe, view }: { assignedToMe: boolean; view: (typeof ACTION_VIEWS)[number]['key'] }) {
  const query = useActions(assignedToMe)
  const gate = <QueryGate query={query} label="actions" />
  if (query.isPending || query.isError) return gate
  const rows = applyActionView(view, query.data.data.items)
  if (rows.length === 0) return <Card info><p>Nothing here. Actions that match this view will appear when they exist.</p></Card>
  return (
    <>
      <section className="item-list"><ul>{rows.map((a) => <ActionRow key={a.actionId} a={a} />)}</ul></section>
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
