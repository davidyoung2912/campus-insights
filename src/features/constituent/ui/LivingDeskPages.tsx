import { useState, type ReactElement, type ReactNode } from 'react'
import { useMutation } from '@tanstack/react-query'
import { isApiError } from '../../../shared/api/errors'
import {
  acknowledgeDeskHandoff, addDeskCallback, addDeskHandoff, addDeskNoticeFlag, addDeskPackage, addDeskQuestion, addDeskRequestComment, arriveDeskBooking, checkDeskGuest, closeDeskQuestion,
  lookupDeskResident, releaseDeskBooking, releaseDeskPackage, resolveDeskPackageIssue, setDeskCallbackOutcome,
} from '../../../shared/api/livingDeskEndpoints'
import type { DeskChoice, DeskPackage, DeskRequest, DeskResident, DeskWorkspace } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Field, SelectField } from '../../../shared/ui/Field'
import { Check, Plus, RefreshCw, Save, Search, Send, X } from '../../../shared/ui/icons'
import { Skeleton } from '../../../shared/ui/Skeleton'
import { ThreadToggle } from '../../../shared/threads/ui/ThreadPanel'
import { formatDay } from '../domain/familyTasks'
import { handoffState, orderPackages, queueSummary } from '../domain/livingDesk'
import { useDeskDelegatePickups, useReleaseDelegatePickup } from '../hooks/useFamilyDelegate'
import {
  bookingLanesPicture, bookingRowId, callbackLanesPicture, callbackRowId, delegateRailPicture, directoryTilesPicture, guestRingPicture, handoffRowId, handoffTimelinePicture, noticeRowId,
  outageTimelinePicture, parcelBarsPicture, parcelRowId, queueLanesPicture, questionTilesPicture, requestStepsPicture, topicBarsPicture,
} from '../domain/livingDeskPictures'
import { useDeskWorkspace, useDeskWrite } from '../hooks/useLivingDesk'
import { Visual } from './Visual'
import { Failed, Line, List, Section } from './staffParts'

/** The front desk's twelve pages (LVP4). One server workspace feeds them all; a resident is looked up only when a page needs one. */

const day = (iso: string) => formatDay(iso.slice(0, 10))
const options = (list: readonly DeskChoice[]) => list.map((c) => ({ value: c.code, label: c.label }))

function Page({ children }: { children: (d: DeskWorkspace) => ReactNode }) {
  const q = useDeskWorkspace()
  if (q.isPending) return <Skeleton height="8rem" />
  if (q.isError || !q.data)
    return (
      <Banner kind="warning" title="The desk could not load" action={<Button icon={RefreshCw} variant="secondary" onClick={() => void q.refetch()}>Try again</Button>}>
        <p>{isApiError(q.error) && q.error.code === 'forbidden' ? 'This account has no front desk assignment.' : 'The server could not be reached. Nothing was changed.'}</p>
      </Banner>
    )
  const d = q.data.data
  return <>{children(d)}<p className="muted">{d.propertyName}. {d.note}</p></>
}

/** Finds a resident by exact preferred name or unit. The search is logged; only name, unit and state come back. */
function ResidentFinder({ children }: { children: (r: DeskResident) => ReactNode }) {
  const find = useMutation({ mutationFn: lookupDeskResident })
  const [term, setTerm] = useState('')
  const found = find.data?.data
  return (
    <Section title="Find a resident">
      <form className="form-flow" onSubmit={(e) => { e.preventDefault(); find.mutate(term) }}>
        <Field label="Preferred name or unit number" value={term} maxLength={40} onChange={(e) => setTerm(e.target.value)} />
        <Button icon={Search} type="submit" disabled={term.trim().length < 2 || find.isPending}>Look up</Button>
        <Failed error={find.error} />
      </form>
      {found && (
        <>
          <p className="muted" role="status">{found.residents.length === 0 ? 'No one matches. ' : ''}{found.note}</p>
          {found.residents.map((r) => (
            <div key={r.ref}>
              <Line title={`${r.name}, unit ${r.unit}`} detail={r.state} />
              {children(r)}
            </div>
          ))}
        </>
      )}
    </Section>
  )
}

const QueuePage = () => (
  <Page>
    {(d) => (
      <>
        <Visual id="desk-queue" data={queueLanesPicture(d)} />
      <Section title="Start of shift">
        <p role="status">{queueSummary(d.queue)}</p>
        <List items={d.queue.map((q, i) => ({ ...q, i }))} empty="Nothing is waiting." row={(q) => ({ key: String(q.i), node: <Line title={`${q.priority === 'High' ? 'High: ' : ''}${q.kind}. ${q.title}`} detail={`${q.detail}. Owner: ${q.owner}.`} /> })} />
      </Section>
      </>
    )}
  </Page>
)

const LookupPage = () => (
  <Page>
    {() => <ResidentFinder>{(r) => <p className="muted">{r.requests.length === 0 ? 'No open repair requests.' : `${r.requests.length} open repair ${r.requests.length === 1 ? 'request' : 'requests'}.`}</p>}</ResidentFinder>}
  </Page>
)

function Intake({ d, resident }: { d: DeskWorkspace; resident: DeskResident }) {
  const add = useDeskWrite(addDeskPackage)
  const [carrier, setCarrier] = useState('PARCEL')
  const [reference, setReference] = useState('')
  const [shelf, setShelf] = useState('')
  return (
    <div className="form-flow">
      <SelectField label="Kind" value={carrier} options={options(d.carriers)} onChange={setCarrier} />
      <Field label="Label reference" value={reference} maxLength={20} onChange={(e) => setReference(e.target.value)} />
      <Field label="Shelf" value={shelf} maxLength={10} onChange={(e) => setShelf(e.target.value)} />
      <Button icon={Plus} disabled={reference.trim().length < 4 || shelf.trim().length < 2 || add.isPending}
        onClick={() => add.mutate({ residentRef: resident.ref, carrier, labelReference: reference, shelf }, { onSuccess: () => { setReference(''); setShelf('') } })}>Take in for {resident.name}</Button>
      <Failed error={add.error} />
      {add.isSuccess && <p role="status">Recorded. The pickup code now shows in the resident’s app.</p>}
    </div>
  )
}

function Parcel({ p }: { p: DeskPackage }) {
  const release = useDeskWrite((code: string) => releaseDeskPackage(p.id, code))
  const resolve = useDeskWrite((reply: string) => resolveDeskPackageIssue(p.issueId ?? '', reply))
  const [text, setText] = useState('')
  const problem = !!p.issueId
  const act = problem ? resolve : release
  return (
    <>
      <Line title={`${p.resident}, unit ${p.unit}: ${p.carrier}`} detail={`${p.shelf ? `Shelf ${p.shelf}. ` : ''}Received ${day(p.received)}.${problem ? ` Reported ${p.issue?.toLowerCase()}.` : ''}`} />
      <div className="form-flow">
        <Field label={problem ? `Reply to ${p.resident} about the parcel` : `Pickup code from ${p.resident}`} value={text} maxLength={problem ? 300 : 12} onChange={(e) => setText(e.target.value)} />
        <Button icon={problem ? Send : Check} variant="secondary" disabled={text.trim().length < 3 || act.isPending} onClick={() => act.mutate(text, { onSuccess: () => setText('') })}>{problem ? 'Resolve' : 'Release'}</Button>
        <Failed error={act.error} />
      </div>
    </>
  )
}

/** A resident's move-in delegate collects with a task code (FAM8); handing over is recorded here. */
function DelegatePickups() {
  const query = useDeskDelegatePickups()
  const release = useReleaseDelegatePickup()
  const [code, setCode] = useState('')
  const d = query.data
  if (!d) return null
  return (
    <Section title="Delegate pickups">
      <Visual id="desk-delegates" data={delegateRailPicture(d)} />
      <List items={d.waiting} empty="No delegate pickup is waiting."
        row={(p) => ({ key: p.id, node: <Line title={`${p.itemLabel} for ${p.resident}, unit ${p.unit}`} detail={`To ${p.delegate}, until ${day(p.expiresAtUtc)}`} /> })} />
      <form className="form-flow" onSubmit={(e) => { e.preventDefault(); release.mutate(code, { onSuccess: () => setCode('') }) }}>
        <Field label="Code the delegate shows" value={code} maxLength={12} onChange={(e) => setCode(e.target.value)} />
        <Button icon={Check} type="submit" disabled={code.trim().length < 6 || release.isPending}>Hand over</Button>
        <Failed error={release.error} />
      </form>
      <p className="muted">{d.note}</p>
    </Section>
  )
}

const PackagesPage = () => (
  <Page>
    {(d) => (
      <>
        <Visual id="desk-parcels" data={parcelBarsPicture(d)} />
        <Section title="Waiting and reported parcels">
          <List items={orderPackages(d.packages)} empty="No parcels are waiting." row={(p) => ({ key: p.id, id: parcelRowId(p.id), node: <Parcel p={p} /> })} />
        </Section>
        <DelegatePickups />
        <ResidentFinder>{(r) => <Intake d={d} resident={r} />}</ResidentFinder>
      </>
    )}
  </Page>
)

function GuestCheck() {
  const check = useDeskWrite(checkDeskGuest)
  const [code, setCode] = useState('')
  return (
    <form className="form-flow" onSubmit={(e) => { e.preventDefault(); check.mutate(code, { onSuccess: () => setCode('') }) }}>
      <Field label="Guest pass code" value={code} maxLength={12} onChange={(e) => setCode(e.target.value)} />
      <Button icon={Check} type="submit" disabled={code.trim().length < 4 || check.isPending}>Check in</Button>
      <Failed error={check.error} />
      {check.isSuccess && <p role="status">Pass is valid. Arrival recorded.</p>}
    </form>
  )
}

const GuestsPage = () => (
  <Page>
    {(d) => (
      <>
        <Visual id="desk-guests" data={guestRingPicture(d)} />
        <Section title="Check a pass"><GuestCheck /></Section>
        <Section title="Expected today">
          <List items={d.guests.map((g, i) => ({ ...g, i }))} empty="No guests are expected today." row={(g) => ({ key: String(g.i), node: <Line title={g.guest} detail={`${g.nights} ${g.nights === 1 ? 'night' : 'nights'}. ${g.arrived ? 'Arrived.' : 'Not arrived.'}`} /> })} />
        </Section>
        <Section title="Guest rules"><ul>{d.guestGuidance.map((g) => <li key={g}>{g}</li>)}</ul></Section>
      </>
    )}
  </Page>
)

function Question({ d }: { d: DeskWorkspace }) {
  const add = useDeskWrite(addDeskQuestion)
  const [category, setCategory] = useState('MAINTENANCE')
  const [summary, setSummary] = useState('')
  const chosen = d.categories.find((c) => c.code === category)
  return (
    <Section title="Answer and route">
      <div className="form-flow">
        <SelectField label="About" value={category} options={d.categories.map((c) => ({ value: c.code, label: c.label }))} onChange={setCategory} />
        {!chosen?.sensitive && <Field label="Short note (optional)" value={summary} maxLength={100} onChange={(e) => setSummary(e.target.value)} />}
      </div>
      {chosen && <p><strong>Say:</strong> {chosen.answer} <span className="muted">Goes to: {chosen.routeTo}.</span></p>}
      <Button icon={Send} disabled={add.isPending} onClick={() => add.mutate({ category, summary: chosen?.sensitive ? null : summary || null, residentRef: null }, { onSuccess: () => setSummary('') })}>Record and route</Button>
      <Failed error={add.error} />
    </Section>
  )
}

function Questions({ d }: { d: DeskWorkspace }) {
  const close = useDeskWrite(closeDeskQuestion)
  return (
    <Section title="Routed questions">
      <List items={d.questions} empty="None yet." row={(q) => ({
        key: q.id,
        node: (
          <div className="item-row">
            <Line title={`${q.category} to ${q.routeTo}`} detail={`${q.summary ?? 'No details kept.'}${q.closed ? ' Closed.' : ''}`} />
            {!q.closed && <Button icon={X} variant="secondary" disabled={close.isPending} onClick={() => close.mutate(q.id)}>Close</Button>}
          </div>
        ),
      })} />
      <Failed error={close.error} />
    </Section>
  )
}

const TriagePage = () => <Page>{(d) => <><Visual id="desk-questions" data={questionTilesPicture(d)} /><Question d={d} /><Questions d={d} /></>}</Page>

function RequestHelp({ d, request }: { d: DeskWorkspace; request: DeskRequest }) {
  const send = useDeskWrite((body: { text: string; contact: string | null }) => addDeskRequestComment(request.id, body))
  const [text, setText] = useState('')
  const [contact, setContact] = useState('')
  return (
    <>
      <Line title={`${request.category}: ${request.status}`} detail={`Reported ${day(request.reported)}. Prefers: ${request.contact}.`} />
      <div className="form-flow">
        <Field label={`Comment the resident will see (${request.category})`} value={text} maxLength={300} onChange={(e) => setText(e.target.value)} />
        <SelectField label="Change reply preference" value={contact} emptyLabel="Keep" options={options(d.methods)} onChange={setContact} />
        <Button icon={Send} variant="secondary" disabled={text.trim().length < 3 || send.isPending} onClick={() => send.mutate({ text, contact: contact || null }, { onSuccess: () => setText('') })}>Add comment</Button>
        <Failed error={send.error} />
        {send.isSuccess && <p role="status">Comment added.</p>}
        <ThreadToggle base="/living/team" subjectType="RESIDENT_REQUEST" subjectId={request.id} />
      </div>
    </>
  )
}

const RequestsPage = () => (
  <Page>
    {(d) => (
      <>
        <ResidentFinder>
          {(r) => r.requests.length === 0 ? <p>No open repair requests.</p> : <><Visual id={`desk-request-${r.ref}`} data={requestStepsPicture(r.requests)} />{r.requests.map((q) => <RequestHelp key={q.id} d={d} request={q} />)}</>}
        </ResidentFinder>
        <p className="muted">The desk cannot close a request or change what the technician wrote.</p>
      </>
    )}
  </Page>
)

function Flag({ d }: { d: DeskWorkspace }) {
  const add = useDeskWrite(addDeskNoticeFlag)
  const [kind, setKind] = useState('MISSING')
  const [notice, setNotice] = useState('')
  const [note, setNote] = useState('')
  const contradictory = kind === 'CONTRADICTORY'
  return (
    <Section title="Flag a problem">
      <div className="form-flow">
        <SelectField label="Problem" value={kind} options={options(d.flagKinds)} onChange={setKind} />
        {contradictory && <SelectField label="Notice" value={notice} emptyLabel="Choose one" options={d.notices.map((n) => ({ value: n.id, label: n.title }))} onChange={setNotice} />}
        <Field label="What is wrong" value={note} maxLength={200} onChange={(e) => setNote(e.target.value)} />
        <Button icon={Send} disabled={note.trim().length < 10 || (contradictory && !notice) || add.isPending}
          onClick={() => add.mutate({ kind, noticeId: contradictory ? notice : null, note }, { onSuccess: () => setNote('') })}>Flag it</Button>
        <Failed error={add.error} />
      </div>
      <List items={d.flags.map((f, i) => ({ ...f, i }))} empty="Nothing flagged." row={(f) => ({ key: String(f.i), node: <Line title={f.kind} detail={f.note} /> })} />
    </Section>
  )
}

const NoticesPage = () => (
  <Page>
    {(d) => (
      <>
        <Visual id="desk-notices" data={outageTimelinePicture(d)} />
        <Section title="Building notices">
          <List items={d.notices} empty="No current notices." row={(n) => ({ key: n.id, id: noticeRowId(n.id), node: <Line title={`${n.category}: ${n.title}`} detail={`${n.body} Posted ${day(n.posted)}.${n.flagged ? ' Flagged by the desk.' : ''}`} /> })} />
          <p className="muted">Give a restoration time only if a notice states one.</p>
        </Section>
        <Flag d={d} />
      </>
    )}
  </Page>
)

function Bookings({ d }: { d: DeskWorkspace }) {
  const arrive = useDeskWrite(arriveDeskBooking)
  const release = useDeskWrite(releaseDeskBooking)
  return (
    <Section title="Today's bookings">
      <List items={d.bookings} empty="Nothing is booked today." row={(b) => ({
        key: b.id,
        id: bookingRowId(b.id),
        node: (
          <>
            <Line title={`${b.amenity}, ${b.time}`} detail={`${b.resident}. Room for ${b.capacity}.${b.rules ? ` ${b.rules}` : ''} ${b.released ? 'Released.' : b.arrived ? 'Arrived.' : 'Expected.'}`} />
            {!b.released && (
              <div className="row">
                {!b.arrived && <Button icon={Check} variant="secondary" disabled={arrive.isPending} onClick={() => arrive.mutate(b.id)}>Arrived</Button>}
                <Button icon={X} variant="secondary" disabled={release.isPending} onClick={() => release.mutate(b.id)}>Release</Button>
              </div>
            )}
          </>
        ),
      })} />
      <Failed error={arrive.error ?? release.error} />
    </Section>
  )
}

const AmenitiesPage = () => <Page>{(d) => <><Visual id="desk-amenities" data={bookingLanesPicture(d)} /><Bookings d={d} /><p className="muted">Send exceptions to the community manager.</p></>}</Page>

const DirectoryPage = () => (
  <Page>
    {(d) => (
      <>
        <Visual id="desk-open" data={directoryTilesPicture(d)} />
        {d.directory.map((r) => (
          <Card key={r.title}>
            <h2>{r.kind === 'EMERGENCY' ? 'Emergency: ' : r.kind === 'ON_CALL' ? 'On call: ' : 'Routine: '}{r.title}</h2>
            <p><strong>{r.contact}</strong>. {r.openNow ? 'Staffed now.' : 'Closed now.'}</p>
            <p>{r.scope} {r.steps}</p>
          </Card>
        ))}
      </>
    )}
  </Page>
)

function CallbackForm({ d, resident }: { d: DeskWorkspace; resident: DeskResident }) {
  const add = useDeskWrite(addDeskCallback)
  const [topic, setTopic] = useState('MAINTENANCE')
  const [method, setMethod] = useState('PHONE')
  const [urgency, setUrgency] = useState('ROUTINE')
  const [window, setWindow] = useState('ANY')
  return (
    <div className="form-flow">
      <SelectField label="Topic" value={topic} options={d.categories.map((c) => ({ value: c.code, label: c.label }))} onChange={setTopic} />
      <SelectField label="By" value={method} options={options(d.methods)} onChange={setMethod} />
      <SelectField label="Urgency" value={urgency} options={options(d.urgencies)} onChange={setUrgency} />
      <SelectField label="When" value={window} options={options(d.windows)} onChange={setWindow} />
      <Button icon={Plus} disabled={add.isPending} onClick={() => add.mutate({ residentRef: resident.ref, topic, method, urgency, window })}>Add callback for {resident.name}</Button>
      <Failed error={add.error} />
      {add.isSuccess && <p role="status">Callback added.</p>}
    </div>
  )
}

function Callbacks({ d }: { d: DeskWorkspace }) {
  const set = useDeskWrite((v: { id: string; outcome: string }) => setDeskCallbackOutcome(v.id, v.outcome))
  return (
    <Section title="Callbacks">
      <List items={d.callbacks} empty="No callbacks." row={(c) => ({
        key: c.id,
        id: callbackRowId(c.id),
        node: (
          <>
            <Line title={`${c.resident}, unit ${c.unit}: ${c.topic}`} detail={`${c.method}, ${c.window.toLowerCase()}, ${c.urgency.toLowerCase()}. ${c.state}. Owner: ${c.owner}.`} />
            {(c.state === 'Open' || c.state === 'Attempted') && (
              <div className="row">
                {d.outcomes.map((o) => <Button key={o.code} icon={o.code === 'COMPLETED' ? Check : o.code === 'ESCALATED' ? Send : Save} variant="secondary" disabled={set.isPending} onClick={() => set.mutate({ id: c.id, outcome: o.code })}>{o.label}</Button>)}
              </div>
            )}
          </>
        ),
      })} />
      <Failed error={set.error} />
    </Section>
  )
}

const CallbacksPage = () => <Page>{(d) => <><Visual id="desk-callbacks" data={callbackLanesPicture(d)} /><Callbacks d={d} /><ResidentFinder>{(r) => <CallbackForm d={d} resident={r} />}</ResidentFinder></>}</Page>

function Handoffs({ d }: { d: DeskWorkspace }) {
  const add = useDeskWrite(addDeskHandoff)
  const ack = useDeskWrite(acknowledgeDeskHandoff)
  const [priority, setPriority] = useState('NORMAL')
  const [text, setText] = useState('')
  return (
    <>
      <Section title="Handoffs">
        <List items={d.handoffs} empty="Nothing has been handed over." row={(h) => ({
          key: h.id,
          id: handoffRowId(h.id),
          node: (
            <div className="item-row">
              <Line title={`${h.priority === 'High' ? 'High: ' : ''}From ${h.from}`} detail={`${h.text} ${handoffState(h)}.`} />
              {h.canAcknowledge && <Button icon={Check} variant="secondary" disabled={ack.isPending} onClick={() => ack.mutate(h.id)}>Acknowledge</Button>}
            </div>
          ),
        })} />
        <Failed error={ack.error} />
      </Section>
      <Section title="Add a handoff">
        <div className="form-flow">
          <SelectField label="Priority" value={priority} options={options(d.priorities)} onChange={setPriority} />
          <Field label="What the next shift needs" value={text} maxLength={300} onChange={(e) => setText(e.target.value)} />
          <Button icon={Plus} disabled={text.trim().length < 10 || add.isPending} onClick={() => add.mutate({ priority, text }, { onSuccess: () => setText('') })}>Add handoff</Button>
          <Failed error={add.error} />
        </div>
        <p className="muted">Keep sensitive incident details out. Use the case system.</p>
      </Section>
    </>
  )
}

const HandoffPage = () => <Page>{(d) => <><Visual id="desk-handoffs" data={handoffTimelinePicture(d)} /><Handoffs d={d} /></>}</Page>

const SummaryPage = () => (
  <Page>
    {(d) => (
      <>
        <Visual id="desk-topics" data={topicBarsPicture(d)} />
        <Section title="Questions by topic">
          <List items={d.summary.questions} empty="None." row={(q) => ({ key: q.label, node: <Line title={q.label} detail={q.count} /> })} />
        </Section>
        <Section title="Open work">
          <p>Handoffs waiting: {d.summary.unacknowledgedHandoffs}. Parcel problems: {d.summary.packageIssues}.</p>
          <p>Median first response to a callback: {d.summary.medianFirstResponseMinutes === null ? 'Unavailable' : `${d.summary.medianFirstResponseMinutes} minutes`}.</p>
          <p className="muted">{d.summary.note}</p>
        </Section>
      </>
    )}
  </Page>
)

/** By the feature each page stands for (LV05-01 to LV05-12). */
const BY_FEATURE: Record<string, () => ReactElement> = {
  'LV05-01': QueuePage, 'LV05-02': LookupPage, 'LV05-03': PackagesPage, 'LV05-04': GuestsPage, 'LV05-05': TriagePage, 'LV05-06': RequestsPage,
  'LV05-07': NoticesPage, 'LV05-08': AmenitiesPage, 'LV05-09': DirectoryPage, 'LV05-10': CallbacksPage, 'LV05-11': HandoffPage, 'LV05-12': SummaryPage,
}

export function DeskPage({ feature }: { feature: string }) {
  const View = BY_FEATURE[feature]
  return View ? <View /> : null
}
