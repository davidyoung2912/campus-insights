import { LISTS } from '../../../shared/tools/listColumns'
import { useReportRows } from '../../../shared/tools/useReportRows'
import { createElement, useState } from 'react'
import { useQuery } from '@tanstack/react-query'
import { Link, useSearchParams } from 'react-router'
import { acknowledgeException, acknowledgeMycroftFinding, returnException } from '../../../shared/api/endpoints'
import { answerRequest, decideHandoff } from '../../../shared/api/expansionEndpoints'
import { acceptDutyHandoff, finishDutyHandoff, getHandoffOptions, getInbox, markInboxRead, returnDutyHandoff, sendDutyHandoff, sendInboxReminder, snoozeInboxRow, unsnoozeInboxRow } from '../../../shared/api/inboxEndpoints'
import { queryKeys } from '../../../shared/api/queryKeys'
import { HandoffDialog } from '../../../shared/handoffs/HandoffDialog'
import type { InboxRow } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button, LinkButton } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Dialog } from '../../../shared/ui/Dialog'
import { Field, SelectField } from '../../../shared/ui/Field'
import { AlarmClock, ArrowRight, Bell, BellOff, CalendarClock, Check, CheckCheck, CircleUser, Info, MessageSquare, RotateCcw, Send, Settings, Users, type LucideIcon } from '../../../shared/ui/icons'
import { useWorkspace } from '../../../shared/workspace/useWorkspace'
import { useWorkMutation } from '../hooks/useWork'
import { LANES, SNOOZE_CHOICES, inAppRoute, laneFrom, rowActions, rowKey, snoozeUntil, unreadIds, type LaneKey, type RowActionKey } from '../logic/inbox'
import { problemText } from '../logic/problemText'
import { reasonOk } from '../logic/ownership'
import { LevelBadge, QueryGate } from './WorkParts'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useAskAboutMark } from '../../../shared/winston/useAskAboutMark'
import { inboxLanes } from '../logic/pictures'

const LANE_ICONS: Record<LaneKey, LucideIcon> = { me: CircleUser, waiting: Users, coming: CalendarClock, info: Info, snoozed: BellOff }
const ACTION_ICONS: Record<RowActionKey, LucideIcon> = {
  acknowledge: CheckCheck, acknowledgeFinding: CheckCheck, answer: MessageSquare, acceptHandoff: Check, returnHandoff: RotateCcw, returnException: RotateCcw,
  acceptDuty: Check, finishDuty: CheckCheck, returnDuty: RotateCcw, handOff: Users, snooze: AlarmClock, unsnooze: Bell, remind: Send, read: Check, open: ArrowRight,
}

type Asking = { kind: 'answer' | 'returnException' | 'returnDuty' | 'snooze'; row: InboxRow }

/** One inbox: what needs me, what I wait on, what is coming and what is only news. Each row is acted on where it is; the server decides what it offers. */
export function InboxSection() {
  const { owner } = useWorkspace()
  const [params] = useSearchParams()
  const lane = laneFrom(params.get('lane'))
  const query = useQuery({ queryKey: queryKeys.work(owner, 'inbox'), queryFn: ({ signal }) => getInbox(signal) })
  const [asking, setAsking] = useState<Asking | null>(null)
  const [told, setTold] = useState('')
  const [passing, setPassing] = useState(false)
  const onAsk = useAskAboutMark('Inbox')
  const run = useWorkMutation((call: () => Promise<unknown>) => call())
  const gate = <QueryGate query={query} label="your inbox" />
  const current = LANES.find((l) => l.key === lane)!
  useReportRows(...LISTS.inbox, query.data?.data[current.field] ?? [])
  if (query.isPending || query.isError) return gate
  const data = query.data.data
  const rows = data[current.field]

  const act = (key: RowActionKey, row: InboxRow) => {
    setTold('')
    const subject = row.subjectId ?? ''
    const item = row.rowId ?? subject
    if (key === 'answer' || key === 'returnException' || key === 'returnDuty' || key === 'snooze') setAsking({ kind: key, row })
    else if (key === 'acceptDuty') run.mutate(() => acceptDutyHandoff(item))
    else if (key === 'finishDuty') run.mutate(() => finishDutyHandoff(item))
    else if (key === 'acknowledge') run.mutate(() => acknowledgeException(subject))
    else if (key === 'acknowledgeFinding') run.mutate(() => acknowledgeMycroftFinding(subject))
    else if (key === 'acceptHandoff' || key === 'returnHandoff') run.mutate(() => decideHandoff(item, key === 'acceptHandoff'))
    else if (key === 'unsnooze') run.mutate(() => unsnoozeInboxRow(row.subjectType, subject))
    else if (key === 'remind') run.mutate(() => sendInboxReminder(row.sourceCode, item), { onSuccess: () => setTold(`Reminder sent about "${row.title}".`) })
    else if (key === 'read') run.mutate(() => markInboxRead(row.notificationIds))
  }

  return (
    <>
      <div className="work-toolbar">
        <nav aria-label="Inbox lanes" className="subnav">
          {LANES.filter((l) => l.key !== 'snoozed' || data.snoozed.length > 0 || lane === 'snoozed').map((l) => (
            <Link key={l.key} to={`/work?tab=inbox&lane=${l.key}`} replace aria-current={l.key === lane ? 'page' : undefined} className="subnav__link">
              {createElement(LANE_ICONS[l.key], { 'aria-hidden': true, focusable: 'false', className: 'btn__icon' })}{l.label} ({data[l.field].length})
            </Link>
          ))}
        </nav>
        <Button icon={Send} variant="secondary" onClick={() => { setTold(''); setPassing(true) }}>Pass to a team</Button>
        <LinkButton icon={Settings} variant="secondary" to="/me/notices">Notices and cover</LinkButton>
        {lane === 'info' && unreadIds(rows).length > 0 && <Button icon={CheckCheck} variant="secondary" disabled={run.isPending} onClick={() => run.mutate(() => markInboxRead(unreadIds(rows)))}>Mark all read</Button>}
      </div>
      {run.isError && <Banner kind="danger" title="That was not done"><p>{problemText(run.error, 'the change')}</p></Banner>}
      <p className="muted" role="status">{told}</p>
      {lane !== 'info' && lane !== 'snoozed' && <Picture id="work-inbox" data={inboxLanes(data)} onAsk={onAsk} />}
      {rows.length === 0 ? <Card info><p>{current.empty}</p></Card> : (
        <section className="item-list" aria-label={current.label}>
          <ul>
            {rows.map((row) => {
              const route = inAppRoute(row.route)
              return (
                <li className="item" key={rowKey(row)}>
                  <p className="item__title">{route ? <Link to={route}>{row.title}</Link> : row.title}</p>
                  <p className="item__meta">
                    {row.severity && <LevelBadge code={row.severity} />}
                    <span>{row.reason}</span>
                    {row.place && <span className="muted">{row.place}</span>}
                    {row.waitingCount > 1 && <span className="muted">{row.waitingCount} waiting</span>}
                    {row.snoozedUntilUtc && <span className="muted">Until {row.snoozedUntilUtc.slice(0, 10)}</span>}
                  </p>
                  <div className="work-actions">
                    {rowActions(row).map((a) => a.key === 'handOff' || a.key === 'open'
                      ? route && <LinkButton key={a.key} icon={ACTION_ICONS[a.key]} variant="secondary" to={route} aria-label={`${a.label}: ${row.title}`}>{a.label}</LinkButton>
                      : <Button key={a.key} icon={ACTION_ICONS[a.key]} variant="secondary" disabled={run.isPending} aria-label={`${a.label}: ${row.title}`} onClick={() => act(a.key, row)}>{a.label}</Button>)}
                  </div>
                </li>
              )
            })}
          </ul>
        </section>
      )}
      {passing && <HandoffDialog queryKey={queryKeys.work(owner, 'handoff-options')} load={getHandoffOptions} send={(body) => run.mutateAsync(() => sendDutyHandoff(body))} onSent={() => setTold('Sent. It is under Waiting on others.')} onClose={() => setPassing(false)} />}
      {asking?.kind === 'snooze' && <SnoozeDialog row={asking.row} onClose={() => setAsking(null)} />}
      {asking && asking.kind !== 'snooze' && <TextDialog kind={asking.kind} row={asking.row} onClose={() => setAsking(null)} />}
    </>
  )
}

function SnoozeDialog({ row, onClose }: { row: InboxRow; onClose: () => void }) {
  const [choice, setChoice] = useState('1')
  const save = useWorkMutation(() => snoozeInboxRow(row.subjectType, row.subjectId ?? '', snoozeUntil(choice, Date.now())))
  return (
    <Dialog title="Snooze" subtext={row.title} icon={AlarmClock} onClose={onClose}>
      <form className="form-flow" onSubmit={(e) => { e.preventDefault(); save.mutate(undefined, { onSuccess: onClose }) }}>
        <SelectField label="Hide it" value={choice} options={SNOOZE_CHOICES} onChange={setChoice} />
        <Button icon={AlarmClock} type="submit" disabled={save.isPending}>Snooze</Button>
      </form>
      {save.isError && <Banner kind="danger" title="Not snoozed"><p>{problemText(save.error, 'the snooze')}</p></Banner>}
    </Dialog>
  )
}

function TextDialog({ kind, row, onClose }: { kind: 'answer' | 'returnException' | 'returnDuty'; row: InboxRow; onClose: () => void }) {
  const [text, setText] = useState('')
  const answering = kind === 'answer'
  const save = useWorkMutation((): Promise<unknown> => answering ? answerRequest(row.rowId ?? '', text.trim()) : kind === 'returnDuty' ? returnDutyHandoff(row.rowId ?? '', text.trim()) : returnException(row.subjectId ?? '', text.trim()))
  const ready = answering ? text.trim() !== '' : reasonOk(text)
  return (
    <Dialog title={answering ? 'Answer' : kind === 'returnDuty' ? 'Return' : 'Not mine'} subtext={row.title} icon={answering ? MessageSquare : RotateCcw} onClose={onClose}>
      <form className="form-flow" onSubmit={(e) => { e.preventDefault(); if (ready) save.mutate(undefined, { onSuccess: onClose }) }}>
        <Field label={answering ? 'Your answer' : 'Why'} hint={answering ? 'No resident names.' : 'At least 5 characters. No resident names.'} maxLength={300} value={text} onChange={(e) => setText(e.target.value)} />
        <Button icon={Send} type="submit" disabled={!ready || save.isPending}>Send</Button>
      </form>
      {save.isError && <Banner kind="danger" title="Not sent"><p>{problemText(save.error, 'your text')}</p></Banner>}
    </Dialog>
  )
}
