import { useState } from 'react'
import { Link, useLocation, useNavigate, useSearchParams } from 'react-router'
import { markNotificationRead } from '../../../shared/api/endpoints'
import { useWorkMutation, useActions, useExceptions, useNotifications } from '../hooks/useWork'
import { ACTION_VIEWS, actionViewFrom, applyActionView } from '../logic/workRules'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { ListChecks, Plus } from '../../../shared/ui/icons'
import { PageHeader } from '../../../shared/ui/PageHeader'
import { readDraftException } from '../../../shared/winston/draftState'
import { WinstonBriefing } from '../../../shared/winston/WinstonBriefing'
import { formatAge } from '../../../shared/widgets/logic/format'
import { ExceptionRow } from './ExceptionRow'
import { NewActionDialog } from './NewActionDialog'
import { NewExceptionDialog } from './NewExceptionDialog'
import { ActionRow, QueryGate } from './WorkParts'
import { problemText } from '../logic/problemText'

type Tab = 'actions' | 'exceptions' | 'notifications'
const TABS: readonly { key: Tab; label: string }[] = [
  { key: 'actions', label: 'Actions' },
  { key: 'exceptions', label: 'Exceptions' },
  { key: 'notifications', label: 'Notifications' },
]

const readDraft = ({ key, state }: { key: string; state: unknown }) => {
  const title = (state as { draftAction?: unknown } | null)?.draftAction
  return { key, title: typeof title === 'string' && title.trim() ? title.slice(0, 200) : undefined, exception: readDraftException(state) }
}

/**
 * Work: actions and follow-ups, exceptions, and in-app notifications. A phone-first list with one tap into a record; changes happen on the record.
 * Writes need a connection (there is no offline queue), and who may change what is the server's decision.
 */
export default function WorkScreen() {
  const [params] = useSearchParams()
  const tab = TABS.find((t) => t.key === params.get('tab'))?.key ?? 'actions'
  const view = actionViewFrom(params.get('view'))
  // A drafted title can arrive from Ask Winston in router state: open the dialog with it, once. The person still reviews and saves.
  const location = useLocation()
  // It can arrive while this screen is already open (the tool drawer sits beside it), so each new visit is read.
  const [draft, setDraft] = useState(() => readDraft(location))
  const { title: draftTitle, exception: draftException } = draft
  const [creating, setCreating] = useState(draftTitle !== undefined || draftException !== undefined)
  if (draft.key !== location.key) {
    const next = readDraft(location)
    if (next.title !== undefined || next.exception !== undefined) {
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
        <nav aria-label="Work sections" className="subnav">
          {TABS.map((t) => <Link key={t.key} to={`/work?tab=${t.key}`} replace aria-current={t.key === tab ? 'page' : undefined} className="subnav__link">{t.label}</Link>)}
        </nav>
        {tab === 'actions' && (
          <>
            <div className="work-toolbar">
              <nav aria-label="Action views" className="subnav">
                {ACTION_VIEWS.map((v) => <Link key={v.key} to={`/work?tab=actions&view=${v.key}`} replace aria-current={v.key === view.key ? 'page' : undefined} className="subnav__link">{v.label}</Link>)}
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

function NotificationList() {
  const query = useNotifications()
  const read = useWorkMutation(markNotificationRead)
  if (query.isPending || query.isError) return <QueryGate query={query} label="notifications" />
  const rows = query.data.data.items
  if (rows.length === 0) return <Card info><p>No notifications. You will see one when an action is assigned to you or someone comments on it.</p></Card>
  return (
    <>
      {read.isError && <p role="alert" className="field__error">{problemText(read.error, 'marking it read')}</p>}
      <section className="item-list">
        <ul>
          {rows.map((n) => (
            <li key={n.notificationId} className="item">
              <p className="item__title">{n.title}{!n.isRead && <span className="badge badge--info"> New</span>}</p>
              <p>{n.summary}</p>
              <p className="item__meta">
                <span className="muted">{formatAge(n.createdAtUtc, query.dataUpdatedAt)}</span>
                {n.relatedEntityId && <Link to={`/work/actions/${n.relatedEntityId}`}>Open the action</Link>}
                {!n.isRead && <Button variant="tertiary" onClick={() => read.mutate(n.notificationId)}>Mark read</Button>}
              </p>
            </li>
          ))}
        </ul>
      </section>
    </>
  )
}
