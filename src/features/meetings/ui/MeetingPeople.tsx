import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { useState } from 'react'
import { Link } from 'react-router'
import { addMeetingTopic, getMeeting, orderMeetingTopics, setMeetingAttendees, setMeetingTopic } from '../../../shared/api/decisionEndpoints'
import type { MeetingDetail } from '../../../shared/api/types'
import { coordinationProblem } from '../../../shared/coordination/logic/coordination'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Field, SelectField } from '../../../shared/ui/Field'
import { ArrowDown, ArrowUp, Check, Plus, Trash2, Users, X } from '../../../shared/ui/icons'
import { formatDate } from '../../../shared/widgets/logic/format'
import { moved } from '../../../shared/data/moved'

const SOURCE: Record<string, string> = { MANUAL: 'Added', CASE: 'Open case', ESCALATION: 'Escalated', OVERDUE: 'Overdue', CHANGE: 'New since last time', DECISION: 'Decision due' }

/** Who attends a meeting, what is on it and what carried over. Folded until asked for. */
export function MeetingPeople({ packId, title }: { packId: string; title: string }) {
  const [open, setOpen] = useState(false)
  const query = useQuery({ queryKey: ['meeting', packId], queryFn: ({ signal }) => getMeeting(packId, signal), enabled: open })
  return (
    <>
      <Button icon={Users} variant="secondary" aria-expanded={open} aria-label={`People and topics of ${title}`} onClick={() => setOpen(!open)}>People and topics</Button>
      {open && query.isError && <Banner kind="warning" title="The meeting could not be loaded"><p>{coordinationProblem(query.error)}</p></Banner>}
      {open && query.data && <Panel meeting={query.data.data} />}
    </>
  )
}

function Panel({ meeting: m }: { meeting: MeetingDetail }) {
  const client = useQueryClient()
  const act = useMutation({
    mutationFn: (run: () => ReturnType<typeof getMeeting>) => run(),
    onSuccess: (r) => client.setQueryData(['meeting', m.packId], r),
  })
  const [topic, setTopic] = useState('')
  const order = (i: number, by: -1 | 1) => act.mutate(() => orderMeetingTopics(m.packId, moved(m.topics, i, by).map((t) => t.id)))
  return (
    <div className="meeting-mode">
      <h3>Topics for {formatDate(m.nextMeetingDate)}</h3>
      {m.topics.length === 0 && <p className="muted">No topics yet.</p>}
      <ul className="plain">
        {m.topics.map((t, i) => (
          <li key={t.id} className="item">
            <p className="item__title">{t.route ? <Link to={t.route}>{t.title}</Link> : t.title}</p>
            <p className="item__meta">
              <span>{SOURCE[t.source] ?? t.source}, {t.addedByName}</span>
              {t.state === 'PROPOSED' && <span className="badge badge--info">Proposed</span>}
              {t.state === 'DONE' && <span className="badge badge--good">Done</span>}
              {t.carriedCount > 0 && <span className="badge badge--warn">Carried {t.carriedCount}</span>}
            </p>
            {m.canRun && (
              <div className="work-actions">
                {t.state === 'PROPOSED' && <Button icon={Check} variant="secondary" onClick={() => act.mutate(() => setMeetingTopic(m.packId, t.id, 'ACCEPTED'))}>Accept</Button>}
                {t.state === 'ACCEPTED' && <Button icon={Check} variant="secondary" onClick={() => act.mutate(() => setMeetingTopic(m.packId, t.id, 'DONE'))}>Done</Button>}
                <Button icon={ArrowUp} variant="tertiary" disabled={i === 0} aria-label={`Move ${t.title} up`} onClick={() => order(i, -1)}>Up</Button>
                <Button icon={ArrowDown} variant="tertiary" disabled={i === m.topics.length - 1} aria-label={`Move ${t.title} down`} onClick={() => order(i, 1)}>Down</Button>
                <Button icon={Trash2} variant="tertiary" aria-label={`Drop ${t.title}`} onClick={() => act.mutate(() => setMeetingTopic(m.packId, t.id, 'DROPPED'))}>Drop</Button>
              </div>
            )}
          </li>
        ))}
      </ul>
      <form className="form-flow" onSubmit={(e) => { e.preventDefault(); act.mutate(() => addMeetingTopic(m.packId, { title: topic })); setTopic('') }} noValidate>
        <Field label="Add a topic" maxLength={160} value={topic} onChange={(e) => setTopic(e.target.value)} />
        <Button icon={Plus} type="submit" disabled={!topic.trim() || act.isPending}>Add</Button>
      </form>
      {m.suggestions.length > 0 && (
        <>
          <h3>Suggested</h3>
          <ul className="plain">
            {m.suggestions.map((s) => (
              <li key={s.subjectId} className="item">
                <p className="item__title"><Link to={s.route}>{s.title}</Link></p>
                <p className="item__meta"><span>{SOURCE[s.source] ?? s.source}</span></p>
                <div className="work-actions">
                  <Button icon={Check} variant="secondary" aria-label={`Accept ${s.title}`} onClick={() => act.mutate(() => addMeetingTopic(m.packId, { source: s.source, subjectId: s.subjectId, state: 'ACCEPTED' }))}>Accept</Button>
                  <Button icon={X} variant="tertiary" aria-label={`Drop ${s.title}`} onClick={() => act.mutate(() => addMeetingTopic(m.packId, { source: s.source, subjectId: s.subjectId, state: 'DROPPED' }))}>Drop</Button>
                </div>
              </li>
            ))}
          </ul>
        </>
      )}
      {m.actions.length > 0 && (
        <>
          <h3>Open actions from earlier meetings</h3>
          <ul className="plain">{m.actions.map((a) => <li key={a.id}><Link to={`/work/actions/${a.id}`}>{a.title}</Link>{a.ownerName ? `, ${a.ownerName}` : ''}{a.dueDate ? `, due ${formatDate(a.dueDate)}` : ''}{a.late && <span className="badge badge--warn"> Late</span>}</li>)}</ul>
        </>
      )}
      <h3>Attendees</h3>
      {m.attendees.length === 0 && <p className="muted">Only the pack owner.</p>}
      <ul className="plain">{m.attendees.map((a) => <li key={a.id}>{a.name}{a.isFacilitator && <span className="badge badge--info"> Facilitator</span>}</li>)}</ul>
      {m.isOwner && <Attendees meeting={m} busy={act.isPending} save={(ids, facilitator) => act.mutate(() => setMeetingAttendees(m.packId, ids, facilitator))} />}
      {act.isError && <Banner kind="danger" title="That was not saved"><p>{coordinationProblem(act.error)}</p></Banner>}
    </div>
  )
}

function Attendees({ meeting: m, busy, save }: { meeting: MeetingDetail; busy: boolean; save: (ids: string[], facilitator: string | undefined) => void }) {
  const [ids, setIds] = useState(() => m.attendees.map((a) => a.id))
  const [facilitator, setFacilitator] = useState(() => m.attendees.find((a) => a.isFacilitator)?.id ?? '')
  return (
    <form className="form-flow" onSubmit={(e) => { e.preventDefault(); save(ids, ids.includes(facilitator) ? facilitator : undefined) }} noValidate>
      <fieldset>
        <legend>Who attends</legend>
        {m.people.map((p) => <label key={p.id} className="check-row"><input type="checkbox" checked={ids.includes(p.id)} onChange={(e) => setIds(e.target.checked ? [...ids, p.id] : ids.filter((x) => x !== p.id))} /> {p.name}</label>)}
      </fieldset>
      <SelectField label="Facilitator" value={facilitator} emptyLabel="You" options={m.people.filter((p) => ids.includes(p.id)).map((p) => ({ value: p.id, label: p.name }))} onChange={setFacilitator} />
      <Button icon={Users} type="submit" disabled={busy}>Save attendees</Button>
    </form>
  )
}
