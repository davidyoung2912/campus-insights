import { useState, type ReactElement, type ReactNode } from 'react'
import { isApiError } from '../../../shared/api/errors'
import {
  acknowledgeAssistantHandoff, acknowledgeAssistantShift, addAssistantAnnouncement, addAssistantConcern, addAssistantHandoff, addAssistantInspection, completeAssistantDuty,
  completeAssistantDutyStep, escalateAssistantDuty, newAssistantCheckInCode, requestAssistantShiftChange, setAssistantEventStep,
} from '../../../shared/api/livingAssistantEndpoints'
import type { AssistantArea, AssistantDuty, AssistantEvent, AssistantShift, AssistantWorkspace } from '../../../shared/api/types'
import { useSession } from '../../../shared/auth/useSession'
import { Banner } from '../../../shared/ui/Banner'
import { Button, LinkButton } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Field, SelectField } from '../../../shared/ui/Field'
import { Check, LogIn, Plus, RefreshCw, Save, Send, X } from '../../../shared/ui/icons'
import { Skeleton } from '../../../shared/ui/Skeleton'
import { formatDay } from '../domain/familyTasks'
import { canComplete, discardDraft, dutyState, inspectionBody, readDraft, saveDraft, unanswered, type InspectionDraft } from '../domain/livingAssistant'
import {
  announcementRowId, announcementStepsPicture, answeredRingPicture, assignmentSpanPicture, attendancePicture, certificateSpanPicture, concernTilesPicture, courseRowId, dutyRailPicture,
  dutyRingPicture, dutyRowId, eventPlacesPicture, eventRowId, handoffRowId, handoffTimelinePicture, inspectionRowId, inspectionTimelinePicture, offboardingRailPicture, setupRingPicture,
  shiftCalendarPicture, shiftRowId,
} from '../domain/livingAssistantPictures'
import { useAssistantWorkspace, useAssistantWrite } from '../hooks/useLivingAssistant'
import { Visual } from './Visual'
import { Failed, Line, List, Section } from './staffParts'

/** The community assistant's twelve pages (LVP5). One server workspace feeds them all. */

const day = (iso: string) => formatDay(iso.slice(0, 10))
const options = (list: readonly { code: string; label: string }[]) => list.map((c) => ({ value: c.code, label: c.label }))

/** A failed refresh keeps the last answer on screen, so a checklist can still be drafted when the connection drops. */
function Page({ children }: { children: (d: AssistantWorkspace) => ReactNode }) {
  const q = useAssistantWorkspace()
  if (q.isPending) return <Skeleton height="8rem" />
  if (!q.data)
    return (
      <Banner kind="warning" title="Your staff pages could not load" action={<Button icon={RefreshCw} variant="secondary" onClick={() => void q.refetch()}>Try again</Button>}>
        <p>{isApiError(q.error) && q.error.code === 'forbidden' ? 'This account has no current community assistant appointment.' : 'The server could not be reached. Nothing was changed.'}</p>
      </Banner>
    )
  const d = q.data.data
  return <><p className="row"><span className="badge badge--info">Staff mode</span> <span className="muted">{d.propertyName}</span></p>{children(d)}<p className="muted">{d.note}</p></>
}

const ModePage = () => (
  <Page>
    {(d) => (
      <>
        <Visual id="assistant-assignment" data={assignmentSpanPicture(d)} />
      <Section title="Your staff account">
        <Line title={`${d.staffName}, ${d.assignment.role.toLowerCase()}`} detail={`${d.propertyName}. Appointed ${day(d.assignment.start)} to ${day(d.assignment.end)}. ${d.assignment.onDuty ? 'On duty now.' : 'Off duty now.'}`} />
        <p>This account is for staff work only and is kept apart from any resident account. To act as a resident, sign out and sign in with that account.</p>
        <p className="row"><LinkButton icon={LogIn} variant="secondary" to="/living/team/me">Sign out from Me</LinkButton></p>
      </Section>
      </>
    )}
  </Page>
)

function Shift({ s }: { s: AssistantShift }) {
  const ack = useAssistantWrite(acknowledgeAssistantShift)
  const ask = useAssistantWrite((v: { kind: string; note: string }) => requestAssistantShiftChange(s.id, v))
  const [note, setNote] = useState('')
  return (
    <>
      <Line title={`${day(s.date)}, ${s.time}`} detail={`${s.role}. ${s.acknowledged ? 'Acknowledged.' : 'Not yet acknowledged.'}${s.request ? ` ${s.request}.` : ''}`} />
      {!s.acknowledged && <Button icon={Check} variant="secondary" disabled={ack.isPending} onClick={() => ack.mutate(s.id)}>Acknowledge</Button>}
      {!s.request && (
        <details>
          <summary>Cannot make it?</summary>
          <div className="form-flow">
            <Field label={`Note for your supervisor about ${day(s.date)}`} value={note} maxLength={200} onChange={(e) => setNote(e.target.value)} />
            <div className="row">
              <Button icon={Send} variant="secondary" disabled={note.trim().length < 3 || ask.isPending} onClick={() => ask.mutate({ kind: 'SWAP', note })}>Ask to swap</Button>
              <Button icon={Send} variant="secondary" disabled={note.trim().length < 3 || ask.isPending} onClick={() => ask.mutate({ kind: 'ABSENCE', note })}>Report an absence</Button>
            </div>
          </div>
        </details>
      )}
      <Failed error={ack.error ?? ask.error} />
    </>
  )
}

const ShiftsPage = () => (
  <Page>
    {(d) => (
      <>
        <Visual id="assistant-shifts" data={shiftCalendarPicture(d)} />
        <Section title="Your shifts">
          <List items={d.shifts} empty="No shifts are scheduled." row={(s) => ({ key: s.id, id: shiftRowId(s.id), node: <Shift s={s} /> })} />
          <p className="muted">A swap or absence request does not change the schedule until a supervisor approves it.</p>
        </Section>
        <Section title="Team coverage">
          <List items={d.team.map((t, i) => ({ ...t, i }))} empty="No one else is scheduled." row={(t) => ({ key: String(t.i), node: <Line title={t.name} detail={`${day(t.date)}, ${t.time}. ${t.role}.`} /> })} />
        </Section>
      </>
    )}
  </Page>
)

function Duty({ t }: { t: AssistantDuty }) {
  const step = useAssistantWrite((stepId: string) => completeAssistantDutyStep(t.id, stepId))
  const done = useAssistantWrite((evidence: string | null) => completeAssistantDuty(t.id, evidence))
  const up = useAssistantWrite((note: string) => escalateAssistantDuty(t.id, note))
  const [evidence, setEvidence] = useState('')
  const [note, setNote] = useState('')
  const open = t.state === 'Open'
  return (
    <Card>
      <h2>{t.title}</h2>
      <p><strong>{dutyState(t)}.</strong> Due {day(t.due)}, {t.dueTime}. {t.place}.</p>
      <p>{t.purpose}</p>
      <p><strong>Safety:</strong> {t.safety} <strong>If stuck:</strong> {t.escalation}</p>
      {t.blocked && <p role="status">{t.blocked}</p>}
      <ul className="family-tasks">
        {t.steps.map((s) => (
          <li key={s.id} className="item-row">
            <span>{s.text}{s.done ? ' (done)' : ''}</span>
            {!s.done && open && !t.blocked && <Button icon={Check} variant="secondary" disabled={step.isPending} onClick={() => step.mutate(s.id)}>Done</Button>}
          </li>
        ))}
      </ul>
      {open && (
        <div className="form-flow">
          {t.evidenceRequired && <Field label={`Evidence code for ${t.title}`} value={evidence} maxLength={20} onChange={(e) => setEvidence(e.target.value)} />}
          <Button icon={Check} disabled={!canComplete(t, evidence) || done.isPending} onClick={() => done.mutate(evidence.trim() || null)}>Complete duty</Button>
          <Field label={`Why ${t.title} needs your supervisor`} value={note} maxLength={200} onChange={(e) => setNote(e.target.value)} />
          <Button icon={Send} variant="secondary" disabled={note.trim().length < 3 || up.isPending} onClick={() => up.mutate(note)}>Escalate</Button>
        </div>
      )}
      <Failed error={step.error ?? done.error ?? up.error} />
    </Card>
  )
}

const DutiesPage = () => <Page>{(d) => <>{d.duties.length === 0 && <Card><p>No duties are assigned to you.</p></Card>}<Visual id="assistant-duty-steps" data={dutyRingPicture(d)} /><Visual id="assistant-duty-dates" data={dutyRailPicture(d)} />{d.duties.map((t) => <div key={t.id} id={dutyRowId(t.id)}><Duty t={t} /></div>)}</>}</Page>

function EventSetup({ e }: { e: AssistantEvent }) {
  const set = useAssistantWrite((v: { code: string; done: boolean; exception: string | null }) => setAssistantEventStep(e.id, v.code, { done: v.done, exception: v.exception }))
  const [exception, setException] = useState('')
  return (
    <Card>
      <h2>{e.title}</h2>
      <p>{day(e.date)}, {e.time}. {e.place}. {e.going} expected{e.capacity ? ` of ${e.capacity}` : ''}.</p>
      <Field label={`Problem to record with the next step for ${e.title} (optional)`} value={exception} maxLength={200} onChange={(ev) => setException(ev.target.value)} />
      <ul className="family-tasks">
        {e.steps.map((s) => (
          <li key={s.code} className="item-row">
            <span>{s.phase}: {s.label}{s.done ? ' (done)' : ''}{s.exception ? `. Problem: ${s.exception}` : ''}</span>
            <Button icon={s.done ? X : Check} variant="secondary" disabled={set.isPending}
              onClick={() => set.mutate({ code: s.code, done: !s.done, exception: s.done ? null : exception.trim() || null }, { onSuccess: () => setException('') })}>{s.done ? 'Undo' : 'Done'}</Button>
          </li>
        ))}
      </ul>
      <Failed error={set.error} />
    </Card>
  )
}

const SetupPage = () => <Page>{(d) => <>{d.events.length === 0 && <Card><p>No events are coming up.</p></Card>}<Visual id="assistant-places" data={eventPlacesPicture(d)} />{d.events[0] && <Visual id="assistant-setup" data={setupRingPicture(d.events[0])} />}{d.events.map((e) => <div key={e.id} id={eventRowId(e.id)}><EventSetup e={e} /></div>)}</>}</Page>

function CheckInEvent({ e }: { e: AssistantEvent }) {
  const make = useAssistantWrite(newAssistantCheckInCode)
  return (
    <Card>
      <h2>{e.title}</h2>
      <p>{day(e.date)}, {e.time}. {e.attended} checked in of {e.going} expected.</p>
      {e.today ? (
        <>
          {e.code && <p role="status">Show this code at the event: <strong>{e.code}</strong>. It changes; make a new one when it expires.</p>}
          <Button icon={RefreshCw} variant="secondary" disabled={make.isPending} onClick={() => make.mutate(e.id)}>{e.code ? 'New code' : 'Show a code'}</Button>
          <Failed error={make.error} />
        </>
      ) : <p className="muted">A code can be made on the day of the event.</p>}
    </Card>
  )
}

const CheckInPage = () => (
  <Page>
    {(d) => (
      <>
        {d.events.length === 0 && <Card><p>No events are coming up.</p></Card>}
        <Visual id="assistant-attendance" data={attendancePicture(d)} />
        {d.events.map((e) => <div key={e.id} id={eventRowId(e.id)}><CheckInEvent e={e} /></div>)}
        <p className="muted">Residents enter the code on their Events page. Staff see counts only, never names.</p>
      </>
    )}
  </Page>
)

function Checklist({ area, draft, onAnswer }: { area: AssistantArea; draft: InspectionDraft; onAnswer: (code: string, answer: 'pass' | 'fail') => void }) {
  return (
    <>
      {area.items.map((i) => (
        <fieldset key={i.code} className="field">
          <legend>{i.label}</legend>
          <div className="row">
            {(['pass', 'fail'] as const).map((a) => (
              <label key={a} className="check"><input type="radio" name={`insp-${i.code}`} checked={draft.answers[i.code] === a} onChange={() => onAnswer(i.code, a)} /> {a === 'pass' ? 'Fine' : 'Problem'}</label>
            ))}
          </div>
        </fieldset>
      ))}
    </>
  )
}

function Inspect({ d }: { d: AssistantWorkspace }) {
  const userId = useSession()?.user.userId ?? ''
  const add = useAssistantWrite(addAssistantInspection)
  const [draft, setDraft] = useState<InspectionDraft>(() => ({ area: d.areas[0]?.code ?? '', listVersion: d.listVersion, answers: {} }))
  const [note, setNote] = useState('')
  const [photo, setPhoto] = useState('')
  const [saved, setSaved] = useState<boolean | null>(null)
  const area = d.areas.find((a) => a.code === draft.area)
  if (!area) return null
  const left = unanswered(area.items, draft.answers)
  return (
    <Section title="New inspection">
      <div className="form-flow">
        <SelectField label="Area" value={draft.area} options={options(d.areas)} onChange={(code) => { setDraft({ area: code, listVersion: d.listVersion, answers: {} }); setSaved(null) }} />
        <Visual id="assistant-answered" data={answeredRingPicture(area.items, draft.answers)} />
        <Checklist area={area} draft={draft} onAnswer={(code, a) => { setDraft({ ...draft, answers: { ...draft.answers, [code]: a } }); setSaved(null) }} />
        <Field label="What you saw (optional, not kept in a draft)" value={note} maxLength={200} onChange={(e) => setNote(e.target.value)} />
        <SelectField label="Sample picture" value={photo} emptyLabel="None" options={options(d.photos)} onChange={setPhoto} />
        <Button icon={Send} disabled={left > 0 || add.isPending}
          onClick={() => add.mutate({ ...inspectionBody(area.items, draft), note: note || null, photoCode: photo || null }, { onSuccess: () => { setDraft({ ...draft, answers: {} }); setNote(''); setPhoto('') } })}>Submit</Button>
        <Button icon={Save} variant="secondary" onClick={() => setSaved(saveDraft(userId, draft))}>Save draft on this device</Button>
        {left > 0 && <p className="muted">{left} {left === 1 ? 'item is' : 'items are'} still to answer.</p>}
        {saved !== null && <p role="status">{saved ? 'Draft saved. Find it on the offline drafts page.' : 'This device would not keep a draft.'}</p>}
        {add.isSuccess && <p role="status">Inspection recorded.</p>}
        <Failed error={add.error} />
      </div>
    </Section>
  )
}

const InspectionPage = () => (
  <Page>
    {(d) => (
      <>
        <Visual id="assistant-inspections" data={inspectionTimelinePicture(d)} />
        <Inspect d={d} />
        <Section title="Your recent inspections">
          <List items={d.inspections} empty="None yet." row={(i) => ({ key: i.id, id: inspectionRowId(i.id), node: <Line title={`${i.area}, ${day(i.atUtc)}`} detail={`${i.failed.length === 0 ? 'No problems.' : `Problems: ${i.failed.join(', ')}.`}${i.note ? ` ${i.note}` : ''}${i.filedReference ? ` Filed to maintenance as ${i.filedReference}.` : ''}`} /> })} />
          <p className="muted">Private homes are not inspected.</p>
        </Section>
      </>
    )}
  </Page>
)

function Draft({ d }: { d: AssistantWorkspace }) {
  const userId = useSession()?.user.userId ?? ''
  const send = useAssistantWrite(addAssistantInspection)
  const [draft, setDraft] = useState(() => readDraft(userId))
  const area = d.areas.find((a) => a.code === draft?.area)
  const drop = () => { discardDraft(userId); setDraft(null) }
  if (!draft || !area)
    return (
      <Section title="Saved draft">
        <p role="status">{send.isSuccess ? 'Sent and removed from this device.' : 'No draft is saved on this device.'}</p>
        <p className="row"><LinkButton icon={Plus} variant="secondary" to="/living/team/field">Start an inspection</LinkButton></p>
      </Section>
    )
  const left = unanswered(area.items, draft.answers)
  const stale = draft.listVersion !== d.listVersion
  return (
    <Section title="Saved draft">
      <Visual id="assistant-draft" data={answeredRingPicture(area.items, draft.answers)} />
      <Line title={area.label} detail={`${area.items.length - left} of ${area.items.length} items answered.${stale ? ' The checklist has changed, so this draft cannot be sent.' : ''}`} />
      <div className="row">
        <Button icon={Send} disabled={stale || left > 0 || send.isPending}
          onClick={() => send.mutate({ ...inspectionBody(area.items, draft), note: null, photoCode: null }, { onSuccess: drop })}>Send now</Button>
        <Button icon={X} variant="secondary" onClick={drop}>Discard</Button>
      </div>
      <Failed error={send.error} />
    </Section>
  )
}

const DraftsPage = () => (
  <Page>
    {(d) => (
      <>
        <Draft d={d} />
        <p className="muted">A draft keeps only the checklist answers, on this device. It is checked again when sent, and saving it does not tell anyone anything. In an emergency, call.</p>
      </>
    )}
  </Page>
)

function Announce({ d }: { d: AssistantWorkspace }) {
  const add = useAssistantWrite(addAssistantAnnouncement)
  const [template, setTemplate] = useState(d.templates[0]?.code ?? '')
  const [audience, setAudience] = useState('BUILDING')
  const chosen = d.templates.find((t) => t.code === template)
  return (
    <Section title="Draft an announcement">
      <div className="form-flow">
        <SelectField label="Template" value={template} options={d.templates.map((t) => ({ value: t.code, label: t.title }))} onChange={setTemplate} />
        <SelectField label="Audience" value={audience} options={options(d.audiences)} onChange={setAudience} />
        {chosen && <p><strong>Preview:</strong> {chosen.title}. {chosen.body}</p>}
        <Button icon={Send} disabled={!chosen || add.isPending} onClick={() => add.mutate({ template, audience })}>Send for approval</Button>
        {add.isSuccess && <p role="status">Waiting for approval. Nothing has been sent to residents.</p>}
        <Failed error={add.error} />
      </div>
    </Section>
  )
}

const AnnouncementsPage = () => (
  <Page>
    {(d) => (
      <>
        <Visual id="assistant-announcements" data={announcementStepsPicture(d)} />
        <Announce d={d} />
        <Section title="Your announcements">
          <List items={d.announcements} empty="None yet." row={(a) => ({ key: a.id, id: announcementRowId(a.id), node: <Line title={`${a.title}: ${a.state}`} detail={`${a.audience}. ${day(a.atUtc)}.`} /> })} />
        </Section>
      </>
    )}
  </Page>
)

function Concern({ d }: { d: AssistantWorkspace }) {
  const add = useAssistantWrite(addAssistantConcern)
  const [category, setCategory] = useState('FACILITIES')
  const [place, setPlace] = useState('LOBBY')
  const [urgency, setUrgency] = useState('TODAY')
  const [danger, setDanger] = useState(false)
  const chosen = d.concernCategories.find((c) => c.code === category)
  return (
    <Section title="Route a concern">
      <Banner kind="warning" title="If anyone is in danger"><p>Call 911 first, then the on-call line 555-0100. This form does not alert anyone by itself.</p></Banner>
      <div className="form-flow">
        <SelectField label="Kind" value={category} options={options(d.concernCategories)} onChange={setCategory} />
        <SelectField label="Where" value={place} options={options(d.places)} onChange={setPlace} />
        <SelectField label="When it is needed" value={urgency} options={options(d.concernUrgencies)} onChange={setUrgency} />
        <label className="check"><input type="checkbox" checked={danger} onChange={(e) => setDanger(e.target.checked)} /> Someone may be in danger</label>
        {chosen && <p>Goes to: {chosen.routeTo}.</p>}
        <Button icon={Send} disabled={add.isPending} onClick={() => add.mutate({ category, place, urgency, danger }, { onSuccess: () => setDanger(false) })}>Route it</Button>
        {add.isSuccess && <p role="status">Routed. Do not investigate or decide the outcome yourself.</p>}
        <Failed error={add.error} />
      </div>
    </Section>
  )
}

const ConcernsPage = () => (
  <Page>
    {(d) => (
      <>
        <Visual id="assistant-concerns" data={concernTilesPicture(d)} />
        <Concern d={d} />
        <Section title="Routed by you">
          <List items={d.concerns} empty="None yet." row={(c) => ({ key: c.id, node: <Line title={`${c.category} to ${c.routeTo}`} detail={`${c.place}. ${c.urgency}.${c.danger ? ' Danger reported.' : ''} ${day(c.atUtc)}.`} /> })} />
        </Section>
      </>
    )}
  </Page>
)

function Handoffs({ d }: { d: AssistantWorkspace }) {
  const add = useAssistantWrite(addAssistantHandoff)
  const ack = useAssistantWrite(acknowledgeAssistantHandoff)
  const [priority, setPriority] = useState('NORMAL')
  const [text, setText] = useState('')
  const open = d.duties.filter((t) => t.state === 'Open')
  return (
    <>
      <Visual id="assistant-handoffs" data={handoffTimelinePicture(d)} />
      <Section title="Still open at your shift">
        <List items={open} empty="No duties are open." row={(t) => ({ key: t.id, node: <Line title={t.title} detail={`${dutyState(t)}. Due ${day(t.due)}, ${t.dueTime}.`} /> })} />
      </Section>
      <Section title="Add a handoff">
        <div className="form-flow">
          <SelectField label="Priority" value={priority} options={options(d.priorities)} onChange={setPriority} />
          <Field label="What happened, what is pending and who is next" value={text} maxLength={300} onChange={(e) => setText(e.target.value)} />
          <Button icon={Plus} disabled={text.trim().length < 10 || add.isPending} onClick={() => add.mutate({ priority, text }, { onSuccess: () => setText('') })}>Add handoff</Button>
          <Failed error={add.error} />
        </div>
        <p className="muted">Keep sensitive incident details out. Route those as a concern.</p>
      </Section>
      <Section title="Handoffs at your property">
        <List items={d.handoffs} empty="Nothing has been handed over." row={(h) => ({
          key: h.id,
          id: handoffRowId(h.id),
          node: (
            <div className="item-row">
              <Line title={`${h.priority === 'High' ? 'High: ' : ''}From ${h.from}`} detail={`${h.text} ${h.acknowledgedBy ? `Acknowledged by ${h.acknowledgedBy}.` : 'Not yet acknowledged.'}`} />
              {h.canAcknowledge && <Button icon={Check} variant="secondary" disabled={ack.isPending} onClick={() => ack.mutate(h.id)}>Acknowledge</Button>}
            </div>
          ),
        })} />
        <Failed error={ack.error} />
      </Section>
    </>
  )
}

const HandoffPage = () => <Page>{(d) => <Handoffs d={d} />}</Page>

const TrainingPage = () => (
  <Page>
    {(d) => (
      <>
        <Visual id="assistant-training" data={certificateSpanPicture(d)} />
      <Section title="Training and eligibility">
        <List items={d.training} empty="No courses." row={(t) => ({
          key: t.course,
          id: courseRowId(t.course),
          node: <Line title={`${t.course}: ${t.state}`} detail={`${t.certification ? 'A certificate is needed. ' : ''}${t.completed ? `Version ${t.version}, completed ${day(t.completed)}. ` : ''}${t.expires ? `Expires ${day(t.expires)}. ` : ''}${t.validatedBy ? `Checked by ${t.validatedBy}.` : ''}`} />,
        })} />
        <p className="muted">A duty that needs a course stays blocked until it is current. Ask your supervisor about exceptions.</p>
      </Section>
      </>
    )}
  </Page>
)

const OffboardingPage = () => (
  <Page>
    {(d) => (
      <>
        <Visual id="assistant-offboarding" data={offboardingRailPicture(d)} />
        <Section title="Your appointment">
          <p>Ends {day(d.assignment.end)}, in {d.assignment.daysLeft} {d.assignment.daysLeft === 1 ? 'day' : 'days'}.</p>
          <ul>{d.assignment.endsWith.map((e) => <li key={e}>{e}</li>)}</ul>
        </Section>
        <Section title="Hand these on before then">
          <List items={d.duties.filter((t) => t.state === 'Open')} empty="No duties are open." row={(t) => ({ key: t.id, node: <Line title={t.title} detail={`Due ${day(t.due)}.`} /> })} />
        </Section>
      </>
    )}
  </Page>
)

/** By the feature each page stands for (LV03-01 to LV03-12). */
const BY_FEATURE: Record<string, () => ReactElement> = {
  'LV03-01': ModePage, 'LV03-02': ShiftsPage, 'LV03-03': DutiesPage, 'LV03-04': SetupPage, 'LV03-05': CheckInPage, 'LV03-06': InspectionPage,
  'LV03-07': AnnouncementsPage, 'LV03-08': ConcernsPage, 'LV03-09': HandoffPage, 'LV03-10': DraftsPage, 'LV03-11': TrainingPage, 'LV03-12': OffboardingPage,
}

export function AssistantPage({ feature }: { feature: string }) {
  const View = BY_FEATURE[feature]
  return View ? <View /> : null
}
