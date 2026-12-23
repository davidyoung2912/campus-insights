import { useState, type ReactElement, type ReactNode } from 'react'
import { isApiError } from '../../../shared/api/errors'
import {
  acknowledgeLivingManagerHandoff, addLivingManagerClosure, addLivingManagerDuty, addLivingManagerEntry, addLivingManagerEvent, addLivingManagerPulse, addLivingManagerUpdate, approveLivingManagerEntry, cancelLivingManagerEvent,
  completeLivingManagerCallback, decideLivingManagerAnnouncement, decideLivingManagerShiftRequest, downloadLivingManagerMeasures, endLivingManagerClosure, handLivingManagerFinding, publishLivingManagerUpdate,
  replyLivingManagerRecovery, setLivingManagerLifecycleRule,
} from '../../../shared/api/livingManagerEndpoints'
import type { LivingManagerAmenity, LivingManagerRecovery, LivingManagerWorkspace } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Field, SelectField } from '../../../shared/ui/Field'
import { Ban, Check, Download, Pause, Play, Plus, RefreshCw, RotateCcw, Send, X } from '../../../shared/ui/icons'
import { Skeleton } from '../../../shared/ui/Skeleton'
import { formatDay } from '../domain/familyTasks'
import { capacityOf, long, minuteOf, percentText } from '../domain/livingManager'
import {
  amenityDemandPicture, audienceBarsPicture, closureSpanPicture, dutyRailPicture, dutyRowId, dutyTilesPicture, entryRowId, eventCalendarPicture, eventPlacesPicture, eventRowId, findingTilesPicture,
  lifecycleJourneyPicture, lowRatingDotsPicture, measureSharesPicture, measureTilesPicture, patternBarsPicture, pulseRatingPicture, pulseResponsePicture, recoveryAgePicture, recoveryRowId, reviewDateRailPicture,
  sendTimelinePicture, updateTilesPicture,
} from '../domain/livingManagerPictures'
import { useLivingManagerProperty, useLivingManagerWorkspace, useLivingManagerWrite } from '../hooks/useLivingManager'
import { Visual } from './Visual'
import { Failed, Line, List, Section } from './staffParts'

/** The community manager's twelve pages (LVP6). One server workspace per property feeds them all. */

const day = (iso: string) => formatDay(iso.slice(0, 10))
const options = (list: readonly { code: string; label: string }[]) => list.map((c) => ({ value: c.code, label: c.label }))

function Page({ children }: { children: (d: LivingManagerWorkspace) => ReactNode }) {
  const q = useLivingManagerWorkspace()
  const { setPropertyId } = useLivingManagerProperty()
  if (q.isPending) return <Skeleton height="8rem" />
  if (!q.data)
    return (
      <Banner kind="warning" title="Your manager pages could not load" action={<Button icon={RefreshCw} variant="secondary" onClick={() => void q.refetch()}>Try again</Button>}>
        <p>{isApiError(q.error) && q.error.code === 'forbidden' ? 'This account has no property as a community manager.' : 'The server could not be reached. Nothing was changed.'}</p>
      </Banner>
    )
  const d = q.data.data
  return (
    <>
      {d.properties.length > 1
        ? <SelectField label="Property" value={d.propertyId} options={d.properties.map((p) => ({ value: p.id, label: p.name }))} onChange={setPropertyId} />
        : <p className="muted">{d.propertyName}</p>}
      {/* Keyed by property, so a half-typed form never carries over to another one. */}
      <div key={d.propertyId} className="form-flow">{children(d)}</div>
      <p className="muted">{d.note}</p>
    </>
  )
}

function EntryForm() {
  const add = useLivingManagerWrite(addLivingManagerEntry)
  const [v, set] = useState({ title: '', detail: '', owner: '', effective: '', review: '' })
  const ready = long(v.title, 3) && long(v.detail, 10) && long(v.owner, 3) && v.effective && v.review > v.effective
  return (
    <Section title="Draft an entry">
      <div className="form-flow">
        <Field label="Title" value={v.title} maxLength={80} onChange={(e) => set({ ...v, title: e.target.value })} />
        <Field label="What residents should know" value={v.detail} maxLength={200} onChange={(e) => set({ ...v, detail: e.target.value })} />
        <Field label="Owner" value={v.owner} maxLength={60} onChange={(e) => set({ ...v, owner: e.target.value })} />
        <Field label="Takes effect" type="date" value={v.effective} onChange={(e) => set({ ...v, effective: e.target.value })} />
        <Field label="Review by" type="date" value={v.review} onChange={(e) => set({ ...v, review: e.target.value })} />
        <Button icon={Plus} disabled={!ready || add.isPending} onClick={() => add.mutate(v, { onSuccess: () => set({ title: '', detail: '', owner: '', effective: '', review: '' }) })}>Save draft</Button>
        <Failed error={add.error} />
      </div>
    </Section>
  )
}

function DirectoryList({ d }: { d: LivingManagerWorkspace }) {
  const approve = useLivingManagerWrite(approveLivingManagerEntry)
  return (
    <Section title="Content and services">
      <List items={d.directory} empty="No entries yet." row={(e) => ({ key: e.id, id: entryRowId(e.id), node: (
        <>
          <Line title={e.title} detail={`${e.detail} Owner: ${e.owner}. From ${day(e.effective)}, review by ${day(e.review)}${e.reviewDue ? ' (review due)' : ''}. ${e.state}.`} />
          {e.state === 'Draft' && <Button icon={Check} variant="secondary" disabled={approve.isPending} onClick={() => approve.mutate(e.id)}>Approve</Button>}
        </>
      ) })} />
      <Failed error={approve.error} />
    </Section>
  )
}

const DirectoryPage = () => <Page>{(d) => <><Visual id="manager-reviews" data={reviewDateRailPicture(d)} /><DirectoryList d={d} /><EntryForm /></>}</Page>

function EventForm({ d }: { d: LivingManagerWorkspace }) {
  const add = useLivingManagerWrite(addLivingManagerEvent)
  const blank = { kind: d.eventKinds[0]?.code ?? '', title: '', detail: '', place: '', date: '', time: '', minutes: '60', capacity: '' }
  const [v, set] = useState(blank)
  const start = minuteOf(v.time)
  const capacity = capacityOf(v.capacity)
  const ready = long(v.title, 3) && long(v.detail, 10) && long(v.place, 3) && v.date && start !== null && Number(v.minutes) >= 15 && capacity !== undefined
  return (
    <Section title="Publish an event">
      <div className="form-flow">
        <SelectField label="Kind" value={v.kind} options={options(d.eventKinds)} onChange={(kind) => set({ ...v, kind })} />
        <Field label="Title" value={v.title} maxLength={60} onChange={(e) => set({ ...v, title: e.target.value })} />
        <Field label="Details, including access" value={v.detail} maxLength={200} onChange={(e) => set({ ...v, detail: e.target.value })} />
        <Field label="Place" value={v.place} maxLength={40} onChange={(e) => set({ ...v, place: e.target.value })} />
        <Field label="Date" type="date" value={v.date} onChange={(e) => set({ ...v, date: e.target.value })} />
        <Field label="Starts" type="time" value={v.time} onChange={(e) => set({ ...v, time: e.target.value })} />
        <Field label="Length in minutes" type="number" min={15} max={720} value={v.minutes} onChange={(e) => set({ ...v, minutes: e.target.value })} />
        <Field label="Capacity" hint="Leave empty for no limit." type="number" min={1} value={v.capacity} onChange={(e) => set({ ...v, capacity: e.target.value })} />
        <Button
          icon={Send}
          disabled={!ready || add.isPending}
          onClick={() => add.mutate({ kind: v.kind, title: v.title, detail: v.detail, place: v.place, date: v.date, startMinute: start ?? 0, durationMinutes: Number(v.minutes), capacity: capacity ?? null }, { onSuccess: () => set(blank) })}
        >
          Publish to residents
        </Button>
        <p className="muted">Every resident of the property can see and join it.</p>
        <Failed error={add.error} />
      </div>
    </Section>
  )
}

function EventList({ d }: { d: LivingManagerWorkspace }) {
  const cancel = useLivingManagerWrite(cancelLivingManagerEvent)
  return (
    <Section title="Coming events">
      <List items={d.events} empty="No events are scheduled." row={(e) => ({ key: e.id, id: eventRowId(e.id), node: (
        <>
          <Line title={`${e.title}${e.cancelled ? ' (cancelled)' : ''}`} detail={`${day(e.date)}, ${e.time}. ${e.place}. ${e.going} going${e.capacity ? ` of ${e.capacity}` : ''}.`} />
          {!e.cancelled && <Button icon={Ban} variant="secondary" disabled={cancel.isPending} onClick={() => cancel.mutate(e.id)}>Cancel event</Button>}
        </>
      ) })} />
      <Failed error={cancel.error} />
    </Section>
  )
}

const CalendarPage = () => <Page>{(d) => <><Visual id="manager-events" data={eventCalendarPicture(d)} /><Visual id="manager-places" data={eventPlacesPicture(d)} /><EventList d={d} /><EventForm d={d} /></>}</Page>

function Amenity({ a, reasons }: { a: LivingManagerAmenity; reasons: LivingManagerWorkspace['closureReasons'] }) {
  const close = useLivingManagerWrite(addLivingManagerClosure)
  const reopen = useLivingManagerWrite(endLivingManagerClosure)
  const [v, set] = useState({ from: '', to: '', reason: reasons[0]?.code ?? '' })
  return (
    <Card>
      <h2>{a.name}</h2>
      <p>Holds {a.capacity}. {a.bookingsAhead} bookings in the next 7 days, {a.waiting} waiting, {a.released} released at the desk in the last 30 days.</p>
      <List items={a.closures} empty="No closure is planned." row={(c) => ({ key: c.id, node: (
        <>
          <Line title={c.reason} detail={`${day(c.from)} to ${day(c.to)}.`} />
          <Button icon={RotateCcw} variant="secondary" disabled={reopen.isPending} onClick={() => reopen.mutate(c.id)}>Reopen</Button>
        </>
      ) })} />
      <details>
        <summary>Close {a.name}</summary>
        <div className="form-flow">
          <SelectField label={`Why ${a.name} closes`} value={v.reason} options={options(reasons)} onChange={(reason) => set({ ...v, reason })} />
          <Field label={`${a.name} closed from`} type="date" value={v.from} onChange={(e) => set({ ...v, from: e.target.value })} />
          <Field label={`${a.name} closed until`} type="date" value={v.to} onChange={(e) => set({ ...v, to: e.target.value })} />
          <Button icon={Ban} variant="secondary" disabled={!v.from || v.to < v.from || close.isPending} onClick={() => close.mutate({ amenityId: a.id, ...v })}>Stop new bookings</Button>
          <p className="muted">Bookings already made are not cancelled.</p>
        </div>
      </details>
      <Failed error={close.error ?? reopen.error} />
    </Card>
  )
}

const AmenitiesPage = () => (
  <Page>{(d) => (d.amenities.length === 0 ? <p>This property has no bookable amenity.</p> : <><Visual id="manager-closures" data={closureSpanPicture(d)} /><Visual id="manager-demand" data={amenityDemandPicture(d)} />{d.amenities.map((a) => <Amenity key={a.id} a={a} reasons={d.closureReasons} />)}</>)}</Page>
)

function Recovery({ k }: { k: LivingManagerRecovery }) {
  const send = useLivingManagerWrite((p, v: { reply: string; close: boolean }) => replyLivingManagerRecovery(p, k.id, v.reply, v.close))
  const [reply, setReply] = useState('')
  const open = k.state === 'Open'
  return (
    <>
      <Line title={`${k.category}: ${k.reason}`} detail={`Opened ${day(k.opened)}${open ? `, ${k.daysOpen} days ago` : ''}. ${k.state}.${k.reply ? ` Reply: ${k.reply}` : ''}`} />
      {open && (
        <div className="form-flow">
          <Field label={`Reply to the resident about ${k.category.toLowerCase()}`} value={reply} maxLength={300} onChange={(e) => setReply(e.target.value)} />
          <div className="row">
            <Button icon={Send} variant="secondary" disabled={!long(reply, 3) || send.isPending} onClick={() => send.mutate({ reply, close: false })}>Reply</Button>
            <Button icon={Check} disabled={!long(reply, 3) || send.isPending} onClick={() => send.mutate({ reply, close: true })}>Reply and close</Button>
          </div>
        </div>
      )}
      <Failed error={send.error} />
    </>
  )
}

function Escalations({ d }: { d: LivingManagerWorkspace }) {
  const done = useLivingManagerWrite(completeLivingManagerCallback)
  return (
    <Section title="Escalated callbacks from the desk">
      <List items={d.callbacks} empty="Nothing is escalated." row={(c) => ({ key: c.id, node: (
        <>
          <Line title={`${c.topic}, unit ${c.unit}`} detail={`${c.urgency}. Asked ${day(c.atUtc)}.`} />
          <Button icon={Check} variant="secondary" disabled={done.isPending} onClick={() => done.mutate(c.id)}>Mark completed</Button>
        </>
      ) })} />
      <Failed error={done.error} />
    </Section>
  )
}

const RecoveryPage = () => (
  <Page>
    {(d) => (
      <>
        <Visual id="manager-recovery-age" data={recoveryAgePicture(d)} />
        <Visual id="manager-ratings" data={lowRatingDotsPicture(d)} />
        <Section title="Still not fixed">
          <List items={d.recovery} empty="No recovery case has been opened." row={(k) => ({ key: k.id, id: recoveryRowId(k.id), node: <Recovery k={k} /> })} />
        </Section>
        <Section title="Low repair ratings">
          <List items={d.lowRatings.map((r, i) => ({ ...r, i }))} empty="No low ratings in the last 90 days." row={(r) => ({ key: String(r.i), node: <Line title={`${r.category}: ${r.rating} of 5`} detail={`${day(r.reported)}.${r.note ? ` "${r.note}"` : ''}`} /> })} />
        </Section>
        <Escalations d={d} />
      </>
    )}
  </Page>
)

function Pulse({ d }: { d: LivingManagerWorkspace }) {
  const add = useLivingManagerWrite(addLivingManagerPulse)
  const [question, setQuestion] = useState('')
  return (
    <>
      <Section title="Ask residents">
        <div className="form-flow">
          <Field label="Question" hint="Answered from 1 to 5. Answering is voluntary." value={question} maxLength={120} onChange={(e) => setQuestion(e.target.value)} />
          <Button icon={Send} disabled={!long(question, 10) || add.isPending} onClick={() => add.mutate(question, { onSuccess: () => setQuestion('') })}>Send in the app</Button>
          <Failed error={add.error} />
        </div>
      </Section>
      <Section title="Questions so far">
        <List items={d.pulses} empty="No question has been asked." row={(p) => ({ key: p.id, node: (
          <Line
            title={p.question}
            detail={`Asked ${day(p.atUtc)}. Sent to ${p.sent}, answered: ${p.answered}. Response rate: ${percentText(p.responsePercent)}. Average: ${p.averageRating ?? 'not shown for a small group'}.`}
          />
        ) })} />
      </Section>
    </>
  )
}

const PulsePage = () => <Page>{(d) => <><Visual id="manager-response" data={pulseResponsePicture(d)} /><Visual id="manager-rating" data={pulseRatingPicture(d)} /><Pulse d={d} /></>}</Page>

function Staff({ d }: { d: LivingManagerWorkspace }) {
  const add = useLivingManagerWrite(addLivingManagerDuty)
  const decide = useLivingManagerWrite((p, v: { shiftId: string; decision: string }) => decideLivingManagerShiftRequest(p, v.shiftId, v.decision))
  const ack = useLivingManagerWrite(acknowledgeLivingManagerHandoff)
  const blank = { title: '', purpose: '', place: '', due: '', time: '', evidence: false }
  const [v, set] = useState(blank)
  const minute = minuteOf(v.time)
  const ready = long(v.title, 3) && long(v.purpose, 10) && long(v.place, 3) && v.due && minute !== null
  return (
    <>
      <Section title="Assign a task">
        <p>{d.assistantName ? `Goes to ${d.assistantName}, the community assistant.` : 'No community assistant is appointed to this property.'}</p>
        {d.assistantName && (
          <div className="form-flow">
            <Field label="Task" value={v.title} maxLength={80} onChange={(e) => set({ ...v, title: e.target.value })} />
            <Field label="Why it matters" value={v.purpose} maxLength={200} onChange={(e) => set({ ...v, purpose: e.target.value })} />
            <Field label="Where" value={v.place} maxLength={40} onChange={(e) => set({ ...v, place: e.target.value })} />
            <Field label="Due date" type="date" value={v.due} onChange={(e) => set({ ...v, due: e.target.value })} />
            <Field label="Due time" type="time" value={v.time} onChange={(e) => set({ ...v, time: e.target.value })} />
            <label className="check"><input type="checkbox" checked={v.evidence} onChange={(e) => set({ ...v, evidence: e.target.checked })} /> Ask for an evidence code</label>
            <Button
              icon={Plus}
              disabled={!ready || add.isPending}
              onClick={() => add.mutate({ title: v.title, purpose: v.purpose, place: v.place, due: v.due, dueMinute: minute ?? 0, evidenceRequired: v.evidence }, { onSuccess: () => set(blank) })}
            >
              Assign task
            </Button>
            <Failed error={add.error} />
          </div>
        )}
      </Section>
      <Section title="Tasks">
        <List items={d.duties} empty="No tasks." row={(t) => ({ key: t.id, id: dutyRowId(t.id), node: <Line title={t.title} detail={`${t.state}. Due ${day(t.due)}, ${t.dueTime}. ${t.place}.${t.escalationNote ? ` Escalated: ${t.escalationNote}` : ''}${t.evidence ? ` Evidence ${t.evidence}.` : ''}`} /> })} />
      </Section>
      <Section title="Swap and absence requests">
        <List items={d.shiftRequests} empty="No requests." row={(s) => ({ key: s.shiftId, node: (
          <>
            <Line title={`${s.name}: ${s.kind.toLowerCase()}`} detail={`${day(s.date)}, ${s.time}. "${s.note}" ${s.state}.`} />
            {s.state === 'Waiting' && (
              <div className="row">
                <Button icon={Check} variant="secondary" disabled={decide.isPending} onClick={() => decide.mutate({ shiftId: s.shiftId, decision: 'APPROVED' })}>Approve</Button>
                <Button icon={X} variant="secondary" disabled={decide.isPending} onClick={() => decide.mutate({ shiftId: s.shiftId, decision: 'DECLINED' })}>Decline</Button>
              </div>
            )}
          </>
        ) })} />
        <p className="muted">Approving records your answer. The schedule itself is not changed here.</p>
        <Failed error={decide.error} />
      </Section>
      <Section title="Shift handoffs">
        <List items={d.handoffs} empty="No handoffs." row={(h) => ({ key: h.id, node: (
          <>
            <Line title={`${h.priority}: ${h.text}`} detail={`From ${h.from}, ${day(h.atUtc)}.${h.acknowledgedBy ? ` Acknowledged by ${h.acknowledgedBy}.` : ''}`} />
            {h.canAcknowledge && <Button icon={Check} variant="secondary" disabled={ack.isPending} onClick={() => ack.mutate(h.id)}>Acknowledge</Button>}
          </>
        ) })} />
        <Failed error={ack.error} />
      </Section>
      <Section title="Concerns staff routed">
        <List items={d.concerns} empty="No concerns." row={(c) => ({ key: c.id, node: <Line title={`${c.category}, ${c.place.toLowerCase()}`} detail={`${c.urgency}.${c.danger ? ' Danger was reported.' : ''} ${day(c.atUtc)}.`} /> })} />
      </Section>
    </>
  )
}

const StaffPage = () => <Page>{(d) => <><Visual id="manager-duties" data={dutyTilesPicture(d)} /><Visual id="manager-duty-dates" data={dutyRailPicture(d)} /><Staff d={d} /></>}</Page>

function Communications({ d }: { d: LivingManagerWorkspace }) {
  const decide = useLivingManagerWrite((p, v: { id: string; approve: boolean }) => decideLivingManagerAnnouncement(p, v.id, v.approve))
  return (
    <>
      <Section title="Announcements from staff">
        <List items={d.announcements} empty="No announcements." row={(a) => ({ key: a.id, node: (
          <>
            <Line title={`${a.title} (${a.audience.toLowerCase()})`} detail={`${a.body} ${a.state}.`} />
            {a.state === 'Waiting for approval' && (
              <div className="row">
                <Button icon={Check} variant="secondary" disabled={decide.isPending} onClick={() => decide.mutate({ id: a.id, approve: true })}>Approve</Button>
                <Button icon={RotateCcw} variant="secondary" disabled={decide.isPending} onClick={() => decide.mutate({ id: a.id, approve: false })}>Send back</Button>
              </div>
            )}
          </>
        ) })} />
        <p className="muted">An approved whole-building announcement is posted to residents’ notices. A floor announcement is approved only, because notices are for the whole building.</p>
        <Failed error={decide.error} />
      </Section>
      <Section title="Notice problems from the desk">
        <List items={d.noticeFlags.map((f, i) => ({ ...f, i }))} empty="Nothing is flagged." row={(f) => ({ key: String(f.i), node: <Line title={f.notice ? `${f.kind}: ${f.notice}` : f.kind} detail={`${f.note} ${day(f.atUtc)}.`} /> })} />
      </Section>
      <Section title="Recent resident messages">
        <List items={d.broadcasts.map((b, i) => ({ ...b, i }))} empty="No messages have been requested for this property." row={(b) => ({ key: String(b.i), node: <Line title={b.title} detail={`${b.state}. Audience ${b.audienceSize}. ${day(b.atUtc)}.`} /> })} />
      </Section>
    </>
  )
}

const CommunicationsPage = () => <Page>{(d) => <><Visual id="manager-sends" data={sendTimelinePicture(d)} /><Visual id="manager-audience" data={audienceBarsPicture(d)} /><Communications d={d} /></>}</Page>

function Lifecycle({ d }: { d: LivingManagerWorkspace }) {
  const toggle = useLivingManagerWrite((p, v: { code: string; paused: boolean }) => setLivingManagerLifecycleRule(p, v.code, v.paused))
  return (
    <Section title="Touchpoints from lease dates">
      <List items={d.lifecycle} empty="No rules." row={(r) => ({ key: r.code, node: (
        <>
          <Line title={`${r.label}${r.paused ? ' (paused)' : ''}`} detail={`${r.daysBefore} days before ${r.anchor}. Due in the next 30 days: ${r.paused ? 'none while paused' : r.due}. ${r.suppression}`} />
          <Button icon={r.paused ? Play : Pause} variant="secondary" disabled={toggle.isPending} onClick={() => toggle.mutate({ code: r.code, paused: !r.paused })}>{r.paused ? 'Resume' : 'Pause'}</Button>
        </>
      ) })} />
      <p className="muted">This plans who is due. Nothing is sent from this page.</p>
      <Failed error={toggle.error} />
    </Section>
  )
}

const LifecyclePage = () => <Page>{(d) => <><Visual id="manager-lifecycle" data={lifecycleJourneyPicture(d)} /><Lifecycle d={d} /></>}</Page>

const PatternsPage = () => (
  <Page>
    {(d) => (
      <>
        <Visual id="manager-patterns" data={patternBarsPicture(d)} />
      <Section title="Last 90 days">
        <List items={d.patterns} empty="Nothing has been recorded." row={(p) => ({ key: `${p.source}:${p.label}`, node: <Line title={`${p.source}: ${p.label}`} detail={`Count: ${p.count}`} /> })} />
        <p className="muted">Small groups are not shown as numbers. A pattern does not say why it happens.</p>
      </Section>
      </>
    )}
  </Page>
)

function Findings({ d }: { d: LivingManagerWorkspace }) {
  const hand = useLivingManagerWrite((p, v: { code: string; owner: string }) => handLivingManagerFinding(p, v.code, v.owner))
  return (
    <Section title="Findings from our own records">
      <List items={d.findings} empty="No finding at the moment." row={(f) => ({ key: f.code, node: (
        <>
          <Line title={f.title} detail={`${f.basis}${f.handedTo ? ` Handed to ${f.handedTo}.` : ''}`} />
          {!f.handedTo && (
            <div className="row">
              {d.findingOwners.map((o) => <Button key={o.code} icon={Send} variant="secondary" disabled={hand.isPending} onClick={() => hand.mutate({ code: f.code, owner: o.code })}>{o.label}</Button>)}
            </div>
          )}
        </>
      ) })} />
      <Failed error={hand.error} />
    </Section>
  )
}

const FindingsPage = () => <Page>{(d) => <><Visual id="manager-findings" data={findingTilesPicture(d)} /><Findings d={d} /></>}</Page>

function Updates({ d }: { d: LivingManagerWorkspace }) {
  const add = useLivingManagerWrite(addLivingManagerUpdate)
  const publish = useLivingManagerWrite(publishLivingManagerUpdate)
  const [v, set] = useState({ youSaid: '', weDid: '', actionId: '' })
  const ready = long(v.youSaid, 10) && long(v.weDid, 10) && v.actionId
  return (
    <>
      <Section title="Updates">
        <List items={d.updates} empty="No updates yet." row={(u) => ({ key: u.id, node: (
          <>
            <Line title={`You said: ${u.youSaid}`} detail={`We did: ${u.weDid} ${u.action}. ${u.state}.`} />
            {u.state === 'Draft' && <Button icon={Send} variant="secondary" disabled={publish.isPending} onClick={() => publish.mutate(u.id)}>Publish to residents</Button>}
          </>
        ) })} />
        <Failed error={publish.error} />
      </Section>
      <Section title="Draft an update">
        {d.completedActions.length === 0
          ? <p>An update needs a completed task or a closed recovery case to point to.</p>
          : (
            <div className="form-flow">
              <SelectField label="Completed action" value={v.actionId} emptyLabel="Choose one" options={d.completedActions.map((a) => ({ value: a.id, label: a.label }))} onChange={(actionId) => set({ ...v, actionId })} />
              <Field label="You said" value={v.youSaid} maxLength={200} onChange={(e) => set({ ...v, youSaid: e.target.value })} />
              <Field label="We did" value={v.weDid} maxLength={200} onChange={(e) => set({ ...v, weDid: e.target.value })} />
              <Button icon={Plus} disabled={!ready || add.isPending} onClick={() => add.mutate(v, { onSuccess: () => set({ youSaid: '', weDid: '', actionId: '' }) })}>Save draft</Button>
              <Failed error={add.error} />
            </div>
          )}
      </Section>
    </>
  )
}

const UpdatesPage = () => <Page>{(d) => <><Visual id="manager-updates" data={updateTilesPicture(d)} /><Updates d={d} /></>}</Page>

function Measures({ d }: { d: LivingManagerWorkspace }) {
  const { propertyId } = useLivingManagerProperty()
  const [state, setState] = useState<'idle' | 'busy' | 'failed'>('idle')
  const download = async () => {
    setState('busy')
    try {
      const url = URL.createObjectURL(await downloadLivingManagerMeasures(propertyId))
      const a = document.createElement('a')
      a.href = url
      a.download = 'resident-experience.csv'
      a.click()
      URL.revokeObjectURL(url)
      setState('idle')
    } catch { setState('failed') }
  }
  return (
    <Section title={`As of ${day(d.asOf)}`}>
      <List items={d.measures} empty="No measures." row={(m) => ({ key: m.label, node: <Line title={`${m.label}: ${m.value}`} detail={m.definition} /> })} />
      <Button icon={Download} variant="secondary" disabled={state === 'busy'} onClick={() => void download()}>Download as CSV</Button>
      {state === 'failed' && <p role="alert" className="field__error">The download did not work. Try again.</p>}
    </Section>
  )
}

const PerformancePage = () => <Page>{(d) => <><Visual id="manager-measures" data={measureTilesPicture(d)} /><Visual id="manager-shares" data={measureSharesPicture(d)} /><Measures d={d} /></>}</Page>

/** By the feature each page stands for (LV04-01 to LV04-12). */
const BY_FEATURE: Record<string, () => ReactElement> = {
  'LV04-01': DirectoryPage, 'LV04-02': CalendarPage, 'LV04-03': AmenitiesPage, 'LV04-04': RecoveryPage, 'LV04-05': PulsePage, 'LV04-06': StaffPage,
  'LV04-07': CommunicationsPage, 'LV04-08': LifecyclePage, 'LV04-09': PatternsPage, 'LV04-10': FindingsPage, 'LV04-11': UpdatesPage, 'LV04-12': PerformancePage,
}

export function LivingManagerPage({ feature }: { feature: string }) {
  const View = BY_FEATURE[feature]
  return View ? <View /> : null
}
