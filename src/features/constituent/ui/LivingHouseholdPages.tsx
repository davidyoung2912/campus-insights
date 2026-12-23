import { useState, type ReactElement, type ReactNode } from 'react'
import { isApiError } from '../../../shared/api/errors'
import {
  addHouseholdTask, addHouseholdTaskNote, completeHouseholdTask, leaveHousehold, replyHouseholdBooking, returnToHousehold, saveHouseholdArrival, saveHouseholdCard, saveHouseholdObservation,
} from '../../../shared/api/livingHouseholdEndpoints'
import type { HouseholdObservation, HouseholdTask, HouseholdWorkspace } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Field, SelectField } from '../../../shared/ui/Field'
import { Check, LogOut, Plus, RefreshCw, RotateCcw, Save, Send, X } from '../../../shared/ui/icons'
import { useReportRows } from '../../../shared/tools/useReportRows'
import { Skeleton } from '../../../shared/ui/Skeleton'
import { formatDay } from '../domain/familyTasks'
import { HOUSEHOLD_TASK_COLUMNS, householdTaskRows } from '../domain/householdRows'
import { boardSummary, orderTasks, taskOwner } from '../domain/livingHousehold'
import {
  arrivalLanesPicture, areaRowId, boardTilesPicture, bookingCalendarPicture, bookingRowId, changeTimelinePicture, conditionTilesPicture, EXIT_FLOW, MEMBERSHIP_FLOW, noteTimelinePicture,
  noticeRowId, noticeTimelinePicture, requestRowId, requestStepsPicture, sharedDueRailPicture, sharedRingPicture, taskRowId,
} from '../domain/livingHouseholdPictures'
import { useHouseholdWorkspace, useHouseholdWrite } from '../hooks/useLivingHousehold'
import { Visual } from './Visual'

/** The roommate's twelve pages (LVP3). One server workspace feeds them all; it holds only what the household chose to share. */

const day = (iso: string) => formatDay(iso.slice(0, 10))

function Page({ children, whenLeft = false }: { children: (d: HouseholdWorkspace) => ReactNode; whenLeft?: boolean }) {
  const q = useHouseholdWorkspace()
  const back = useHouseholdWrite(returnToHousehold)
  if (q.isPending) return <Skeleton height="8rem" />
  if (q.isError || !q.data)
    return (
      <Banner kind="warning" title="Your household could not load" action={<Button icon={RefreshCw} variant="secondary" onClick={() => void q.refetch()}>Try again</Button>}>
        <p>{isApiError(q.error) && q.error.code === 'forbidden' ? 'This account is not linked to a household.' : 'The server could not be reached. Nothing was changed.'}</p>
      </Banner>
    )
  const d = q.data.data
  if (d.state === 'LEFT' && !whenLeft)
    return (
      <Banner kind="info" title="You have left this household" action={<Button icon={RotateCcw} variant="secondary" disabled={back.isPending} onClick={() => back.mutate(undefined)}>Return (demonstration)</Button>}>
        <p>Your access ended when you left. Returning exists only so this demonstration account can be shown again.</p>
      </Banner>
    )
  return <>{children(d)}<p className="muted">{d.note}</p></>
}

function Failed({ error }: { error: unknown }) {
  if (!error) return null
  const first = isApiError(error) ? Object.values(error.fieldErrors ?? {})[0]?.[0] : undefined
  return <p role="alert" className="field__error">{first ?? (isApiError(error) ? error.message : 'That did not work. Nothing was changed.')}</p>
}

function Section({ title, children }: { title: string; children: ReactNode }) {
  return <Card><h2>{title}</h2>{children}</Card>
}

function Rows({ rows, empty }: { rows: readonly { key: string; id?: string; title: string; detail: string }[]; empty: string }) {
  if (rows.length === 0) return <p>{empty}</p>
  return <ul className="family-tasks">{rows.map((r) => <li key={r.key} id={r.id}><strong>{r.title}</strong><br />{r.detail}</li>)}</ul>
}

const members = (d: HouseholdWorkspace) => d.members.map((m) => ({ key: String(m.no), title: m.isMe ? `${m.name} (you)` : m.name, detail: m.intro ? `${m.role}. ${m.intro}` : m.role }))

const MembershipPage = () => (
  <Page>
    {(d) => (
      <>
        <Visual id="household-membership" data={MEMBERSHIP_FLOW} />
        <Section title={`${d.homeLabel}, ${d.propertyName}`}><p>{d.basis}</p><p>Since {day(d.since)}.</p></Section>
        <Section title="People in the home"><Rows rows={members(d)} empty="No one is listed." /></Section>
      </>
    )}
  </Page>
)

const SharedViewPage = () => (
  <Page>
    {(d) => (
      <>
        <Visual id="household-shared" data={sharedRingPicture(d)} />
        <Visual id="household-due" data={sharedDueRailPicture(d)} />
        <Section title="Shared with the household">
          <Rows empty="Nothing has been shared yet." rows={[
            ...d.requests.map((r) => ({ key: r.id, title: `Repair: ${r.category}`, detail: `Shared by ${r.sharedBy}. ${r.status}.` })),
            ...d.bookings.map((b) => ({ key: b.id, title: b.amenity, detail: `Shared by ${b.sharedBy}. ${day(b.date)}, ${b.time}.` })),
            ...d.tasks.filter((t) => !t.private).map((t) => ({ key: t.id, title: t.title, detail: `Household task. ${taskOwner(t)}.` })),
          ]} />
        </Section>
        <Section title="Yours alone">
          <Rows empty="You have no private items." rows={[
            ...d.tasks.filter((t) => t.private).map((t) => ({ key: t.id, title: t.title, detail: 'Private task.' })),
            ...d.observations.filter((o) => o.condition).map((o) => ({ key: o.areaCode, title: o.area, detail: 'Your room condition note.' })),
          ]} />
        </Section>
      </>
    )}
  </Page>
)

function AddTask({ d }: { d: HouseholdWorkspace }) {
  const add = useHouseholdWrite(addHouseholdTask)
  const [title, setTitle] = useState('')
  const [who, setWho] = useState('')
  const [due, setDue] = useState('')
  const [isPrivate, setPrivate] = useState(false)
  const me = d.members.find((m) => m.isMe)
  const submit = () => add.mutate(
    { title, assigneeNo: isPrivate ? me?.no ?? null : who ? Number(who) : null, due: due || null, private: isPrivate },
    { onSuccess: () => { setTitle(''); setDue('') } },
  )
  return (
    <Section title="Add a task">
      <div className="form-flow">
        <Field label="What needs doing" value={title} maxLength={80} onChange={(e) => setTitle(e.target.value)} />
        {!isPrivate && <SelectField label="Who" value={who} emptyLabel="Anyone" options={d.members.map((m) => ({ value: String(m.no), label: m.name }))} onChange={setWho} />}
        <Field label="Due (optional)" type="date" value={due} onChange={(e) => setDue(e.target.value)} />
        <label><input type="checkbox" checked={isPrivate} onChange={(e) => setPrivate(e.target.checked)} /> Private to me</label>
        <Button icon={Plus} disabled={title.trim().length < 3 || add.isPending} onClick={submit}>Add task</Button>
        <Failed error={add.error} />
      </div>
    </Section>
  )
}

function Thread({ task }: { task: HouseholdTask }) {
  const send = useHouseholdWrite((text: string) => addHouseholdTaskNote(task.id, text))
  const [text, setText] = useState('')
  return (
    <>
      {task.notes.length > 0 && <ul>{task.notes.map((n) => <li key={n.atUtc + n.by}><strong>{n.by}:</strong> {n.text}</li>)}</ul>}
      <div className="form-flow">
        <Field label={`Message about ${task.title}`} value={text} maxLength={300} onChange={(e) => setText(e.target.value)} />
        <Button icon={Send} variant="secondary" disabled={text.trim().length < 3 || send.isPending} onClick={() => send.mutate(text, { onSuccess: () => setText('') })}>Send</Button>
        <Failed error={send.error} />
      </div>
    </>
  )
}

function TaskList({ d, threads }: { d: HouseholdWorkspace; threads?: boolean }) {
  const done = useHouseholdWrite(completeHouseholdTask)
  useReportRows('Open shared tasks', HOUSEHOLD_TASK_COLUMNS, householdTaskRows(d.tasks))
  return (
    <Section title={threads ? 'Task messages' : 'Board'}>
      <p role="status">{boardSummary(d.tasks)}</p>
      <ul className="family-tasks">
        {orderTasks(d.tasks).map((t) => (
          <li key={t.id} id={taskRowId(t.id)}>
            <div className="item-row">
              <p><strong>{t.title}</strong><br />{t.done ? 'Done' : taskOwner(t)}{t.due && !t.done ? `, due ${day(t.due)}` : ''}</p>
              {!threads && !t.done && t.mine && <Button icon={Check} variant="secondary" disabled={done.isPending} onClick={() => done.mutate(t.id)}>Done</Button>}
            </div>
            {threads && <Thread task={t} />}
          </li>
        ))}
      </ul>
      <Failed error={done.error} />
    </Section>
  )
}

const BoardPage = () => <Page>{(d) => <><Visual id="household-board" data={boardTilesPicture(d)} /><TaskList d={d} /><AddTask d={d} /></>}</Page>
const MessagesPage = () => (
  <Page>{(d) => <><Banner kind="info" title="One thread per task"><p>Messages belong to a shared task. There is no household feed.</p></Banner><Visual id="household-messages" data={noteTimelinePicture(d)} /><TaskList d={d} threads /></>}</Page>
)

const RequestsPage = () => (
  <Page>
    {(d) => (
      <>
        <Visual id="household-repairs" data={requestStepsPicture(d)} />
      <Section title="Repairs shared with you">
        <Rows empty="No one has shared a repair request." rows={d.requests.map((r) => ({ key: r.id, id: requestRowId(r.id), title: r.category, detail: `${r.status}. Reported ${day(r.reported)} by ${r.sharedBy}.` }))} />
        <p>You see the kind of problem and where it stands, not the description or the replies.</p>
      </Section>
      </>
    )}
  </Page>
)

function Bookings({ d }: { d: HouseholdWorkspace }) {
  const reply = useHouseholdWrite((v: { id: string; coming: boolean }) => replyHouseholdBooking(v.id, v.coming))
  return (
    <Section title="Bookings that name you">
      {d.bookings.length === 0 && <p>No booking names you.</p>}
      <ul className="family-tasks">
        {d.bookings.map((b) => (
          <li key={b.id} id={bookingRowId(b.id)}>
            <p><strong>{b.amenity}</strong><br />{day(b.date)}, {b.time}. Booked by {b.sharedBy}. {b.reply === 'COMING' ? 'You are coming.' : b.reply === 'NOT_COMING' ? 'You are not coming.' : 'You have not answered.'}</p>
            <p className="button-row">
              <Button icon={Check} variant="secondary" disabled={reply.isPending} onClick={() => reply.mutate({ id: b.id, coming: true })}>I am coming</Button>
              <Button icon={X} variant="secondary" disabled={reply.isPending} onClick={() => reply.mutate({ id: b.id, coming: false })}>I cannot come</Button>
            </p>
          </li>
        ))}
      </ul>
      <Failed error={reply.error} />
    </Section>
  )
}
const BookingsPage = () => <Page>{(d) => <><Visual id="household-bookings" data={bookingCalendarPicture(d)} /><Bookings d={d} /></>}</Page>

function ArrivalForm({ d }: { d: HouseholdWorkspace }) {
  const save = useHouseholdWrite(saveHouseholdArrival)
  const [date, setDate] = useState(d.myArrival.date ?? '')
  const [window, setWindow] = useState(d.myArrival.window ?? '')
  const [shared, setShared] = useState(d.myArrival.shared)
  return (
    <Section title="Your arrival">
      <div className="form-flow">
        <Field label="Date" type="date" value={date} onChange={(e) => setDate(e.target.value)} />
        <SelectField label="Time of day" value={window} emptyLabel="Choose…" options={d.windows.map((c) => ({ value: c.code, label: c.label }))} onChange={setWindow} />
        <label><input type="checkbox" checked={shared} onChange={(e) => setShared(e.target.checked)} /> Show the household</label>
        <Button icon={Save} disabled={!date || !window || save.isPending} onClick={() => save.mutate({ date, window, shared })}>Save</Button>
        {save.isSuccess && <p role="status">Saved.</p>}
        <Failed error={save.error} />
      </div>
    </Section>
  )
}
const ArrivalPage = () => (
  <Page>
    {(d) => (
      <>
        <Visual id="household-arrivals" data={arrivalLanesPicture(d)} />
        <ArrivalForm d={d} />
        <Section title="Others who shared">
          <Rows empty="No one else has shared an arrival." rows={d.arrivals.filter((a) => !a.isMe).map((a, i) => ({ key: `${a.name}${i}`, title: a.name, detail: a.date ? `${day(a.date)}, ${a.when}` : 'Has not booked an arrival time yet.' }))} />
        </Section>
      </>
    )}
  </Page>
)

function AreaForm({ area, photos }: { area: HouseholdObservation; photos: HouseholdWorkspace['photos'] }) {
  const save = useHouseholdWrite((v: { condition: string; note: string | null; photoCode: string | null }) => saveHouseholdObservation(area.areaCode, v))
  const [condition, setCondition] = useState(area.condition ?? '')
  const [note, setNote] = useState(area.note ?? '')
  const [photo, setPhoto] = useState(area.photoCode ?? '')
  return (
    <Section title={area.area}>
      <div className="form-flow">
        <SelectField label={`${area.area} condition`} value={condition} emptyLabel="Not recorded" options={[{ value: 'OK', label: 'Fine' }, { value: 'DEFECT', label: 'Something is wrong' }]} onChange={setCondition} />
        {condition === 'DEFECT' && (
          <>
            <Field label="What you saw" value={note} maxLength={200} onChange={(e) => setNote(e.target.value)} />
            <SelectField label="Photo (sample)" value={photo} emptyLabel="None" options={photos.map((c) => ({ value: c.code, label: c.label }))} onChange={setPhoto} />
          </>
        )}
        <Button icon={Save} variant="secondary" disabled={!condition || save.isPending} onClick={() => save.mutate({ condition, note: condition === 'DEFECT' ? note : null, photoCode: condition === 'DEFECT' && photo ? photo : null })}>Save</Button>
        {save.isSuccess && <p role="status">Saved.</p>}
        <Failed error={save.error} />
      </div>
    </Section>
  )
}
const ConditionPage = () => (
  <Page>
    {(d) => (
      <>
        <Banner kind="info" title="Your own observations"><p>These are marked as reported by a resident. They are not an inspection and change no one’s deposit.</p></Banner>
        <Visual id="household-condition" data={conditionTilesPicture(d)} />
        {d.observations.map((o) => <div key={o.areaCode} id={areaRowId(o.areaCode)}><AreaForm area={o} photos={d.photos} /></div>)}
      </>
    )}
  </Page>
)

const GuidePage = () => (
  <Page>
    {(d) => d.guide ? (
      <Section title={`${d.propertyName} guide`}>
        <h3>Arrival</h3><p>{d.guide.arrival}</p><h3>Parking</h3><p>{d.guide.parking}</p><h3>Loading</h3><p>{d.guide.loading}</p><h3>Utilities and services</h3><p>{d.guide.services}</p>
        <p className="muted">Reviewed {day(d.guide.reviewedOn)}.</p>
      </Section>
    ) : <Banner kind="info" title="No guide yet"><p>Ask the front desk.</p></Banner>}
  </Page>
)

const NoticesPage = () => (
  <Page>
    {(d) => (
      <>
        <Visual id="household-notices" data={noticeTimelinePicture(d)} />
      <Section title="Building notices">
        <Rows empty="There are no current notices." rows={d.notices.map((n, i) => ({ key: n.title + n.posted, id: noticeRowId(i), title: n.title, detail: `${n.category}, ${day(n.posted)}. ${n.body}` }))} />
      </Section>
      </>
    )}
  </Page>
)

function CardForm({ d }: { d: HouseholdWorkspace }) {
  const save = useHouseholdWrite(saveHouseholdCard)
  const [shared, setShared] = useState(d.sharing.shared)
  const [intro, setIntro] = useState(d.sharing.intro ?? '')
  return (
    <Section title="What the household sees about you">
      <div className="form-flow">
        <label><input type="checkbox" checked={shared} onChange={(e) => setShared(e.target.checked)} /> Show my first name and introduction</label>
        <Field label="Introduction" value={intro} maxLength={200} onChange={(e) => setIntro(e.target.value)} />
        <Button icon={Save} disabled={save.isPending} onClick={() => save.mutate({ shared, intro })}>Save</Button>
        {save.isSuccess && <p role="status">Saved.</p>}
        <Failed error={save.error} />
      </div>
    </Section>
  )
}
const PrivacyPage = () => (
  <Page>
    {(d) => (
      <>
        <Visual id="household-changes" data={changeTimelinePicture(d)} />
        <CardForm d={d} />
        <Section title="What you can see">
          <p>Shared repairs ({d.requests.length}), bookings that name you ({d.bookings.length}), household tasks, building notices and the property guide. Never a lease, balance, repair description or message.</p>
        </Section>
        <Section title="Changes">
          <Rows empty="No changes recorded." rows={d.log.map((l, i) => ({ key: `${l.atUtc}${i}`, title: l.action, detail: day(l.atUtc) }))} />
        </Section>
      </>
    )}
  </Page>
)

function Exit() {
  const leave = useHouseholdWrite(leaveHousehold)
  const [sure, setSure] = useState(false)
  return (
    <Section title="Leave the household">
      <p>Access ends at once: you will no longer see anything shared, and your shared details are no longer shown.</p>
      <div className="form-flow">
        <label><input type="checkbox" checked={sure} onChange={(e) => setSure(e.target.checked)} /> I understand</label>
        <Button icon={LogOut} disabled={!sure || leave.isPending} onClick={() => leave.mutate(undefined)}>Leave household</Button>
        <Failed error={leave.error} />
      </div>
    </Section>
  )
}
const ExitPage = () => (
  <Page>{(d) => <><Visual id="household-exit" data={EXIT_FLOW} /><Section title="Your access"><p>{d.basis} Since {day(d.since)}. It ends when you leave or when your place in the home ends.</p></Section><Exit /></>}</Page>
)

/** By the feature each page stands for (LV02-01 to LV02-12). */
const PAGES: Readonly<Record<string, () => ReactElement>> = {
  'LV02-01': MembershipPage, 'LV02-02': SharedViewPage, 'LV02-03': BoardPage, 'LV02-04': RequestsPage, 'LV02-05': BookingsPage, 'LV02-06': ArrivalPage,
  'LV02-07': ConditionPage, 'LV02-08': GuidePage, 'LV02-09': NoticesPage, 'LV02-10': MessagesPage, 'LV02-11': PrivacyPage, 'LV02-12': ExitPage,
}

export function HouseholdPage({ source }: { source: string }) {
  const Feature = PAGES[source]
  return Feature ? <Feature /> : null
}
