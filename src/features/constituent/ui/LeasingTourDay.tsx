import { useState, type ReactNode, Fragment } from 'react'
import { checksRingPicture, howFlowPicture } from '../domain/leasingPictures'
import { useSearchParams } from 'react-router'
import { isApiError } from '../../../shared/api/errors'
import type { TourDay, TourDayProperty, TourDayTour } from '../../../shared/api/types'
import { useSession } from '../../../shared/auth/useSession'
import { Banner } from '../../../shared/ui/Banner'
import { Button, LinkButton } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Field, SelectField } from '../../../shared/ui/Field'
import { CalendarPlus, Check, CircleSlash, KeyRound, LogIn, RefreshCw, Save, Send, TriangleAlert, UserPlus } from '../../../shared/ui/icons'
import { Skeleton } from '../../../shared/ui/Skeleton'
import type { PictureData } from '../../../shared/visual/logic/model'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useHelpAboutPictures } from '../../../shared/visual/ui/useHelpAboutPictures'
import { capacityPicture, tourLanesPicture, tourPoints, tourRowId } from '../domain/tourPictures'
import {
  arrivalRingPicture, closeoutSplitPicture, eligibilityTilesPicture, entryTimelinePicture, exceptionRowId, exceptionSplitPicture, messageTimelinePicture, outcomeSplitPicture, propertyRowId,
  readinessRingPicture, routeJourneyPicture, stopRowId,
} from '../domain/leasingTourDayPictures'
import { formatDay } from '../domain/familyTasks'
import { PARTY_OPTIONS, tourDayRoute, type TourDayPage } from '../domain/leasingTourDay'
import { useTourSlots } from '../hooks/useLeasingPublic'
import {
  useAssignHost, useCheckIn, useCloseDay, useCloseException, useCredential, useRaiseException, useReadiness, useSelfGuided, useTourDay, useTourMessage, useTourMove, useTourOutcome, useWalkIn,
} from '../hooks/useLeasingTourDay'

const when = (iso: string) => formatDay(iso.slice(0, 10))
const options = (list: readonly { code: string; label: string }[]) => list.map((c) => ({ value: c.code, label: c.label }))
const words = (code: string) => code.toLowerCase().replaceAll('_', ' ')

function Failed({ error }: { error: unknown }) {
  if (!error) return null
  const fields = isApiError(error) ? Object.values(error.fieldErrors ?? {}).flat() : []
  return <p role="alert" className="field__error">{fields.length > 0 ? fields.join(' ') : isApiError(error) ? error.message : 'That did not work and nothing was saved.'}</p>
}

const Badge = ({ tone, children }: { tone: 'good' | 'warn' | 'neutral'; children: ReactNode }) => <span className={`family-badge family-badge--${tone}`}>{children}</span>

const Tick = ({ label, checked, onChange }: { label: string; checked: boolean; onChange: (v: boolean) => void }) => (
  <label className="choice"><input type="checkbox" checked={checked} onChange={(e) => onChange(e.target.checked)} /><span>{label}</span></label>
)

/** Loads the day in the address (today when none), with the date chooser above every coordinator page. */
function Day({ page, children }: { page: TourDayPage; children: (d: TourDay) => ReactNode }) {
  const [params, setParams] = useSearchParams()
  const q = useTourDay(params.get('date') ?? '')
  if (q.isPending) return <Skeleton height="12rem" />
  if (q.isError || !q.data)
    return (
      <Banner kind="warning" title="This page could not load" action={<Button icon={RefreshCw} variant="secondary" onClick={() => void q.refetch()}>Try again</Button>}>
        <p>{isApiError(q.error) && q.error.code === 'forbidden' ? 'Only a tour coordinator has these pages.' : 'The server could not be reached. Nothing was changed.'}</p>
      </Banner>
    )
  const d = q.data.data
  return (
    <>
      <div className="form-flow">
        <SelectField label="Day" value={d.date} options={d.dates.map((x) => ({ value: x.date, label: `${x.label} (${x.count})` }))}
          onChange={(date) => setParams({ date }, { replace: true, preventScrollReset: true })} />
      </div>
      <div key={`${page}-${d.date}`}>{children(d)}</div>
    </>
  )
}

function Tours({ tours, empty = 'No tours on this day.', children }: { tours: readonly TourDayTour[]; empty?: string; children: (t: TourDayTour) => ReactNode }) {
  if (tours.length === 0) return <p className="muted">{empty}</p>
  return <ul className="family-tasks">{tours.map((t) => <li key={t.id} id={tourRowId(t.id)} className="family-task">{children(t)}</li>)}</ul>
}

function Heading({ tour }: { tour: TourDayTour }) {
  return (
    <>
      <strong>{tour.timeLabel}, {tour.givenName}</strong> <Badge tone={tour.status === 'ATTENDED' ? 'good' : tour.status === 'BOOKED' ? 'neutral' : 'warn'}>{tour.statusLabel}</Badge>
      {tour.walkIn && <> <Badge tone="neutral">Walk-in</Badge></>}
      <p className="muted">{tour.propertyName}. Party of {tour.partySize}{tour.accessNeed ? `, access need: ${words(tour.accessNeed)}` : ''}.</p>
    </>
  )
}

function HostPicker({ tour, property }: { tour: TourDayTour; property: TourDayProperty | undefined }) {
  const save = useAssignHost()
  if (tour.status !== 'BOOKED' || !property) return <p className="muted">Host: {tour.hostName ?? 'none'}.</p>
  return (
    <div className="form-flow">
      <SelectField label="Host" value={tour.hostName ?? ''} emptyLabel="No host" options={property.hosts.map((h) => ({ value: h, label: h }))}
        onChange={(hostName) => hostName && save.mutate({ id: tour.id, body: { hostName } })} />
      <Failed error={save.error} />
    </div>
  )
}

/** One picture on a coordinator page, with the helper to ask about it. */
function DayPicture({ id, data }: { id: string; data: PictureData }) {
  const ask = useHelpAboutPictures()
  return <Picture id={id} data={data} points={[]} onAsk={ask} />
}

function RosterPictures({ day }: { day: TourDay }) {
  const ask = useHelpAboutPictures()
  const lanes = tourLanesPicture(day)
  return (
    <>
      <Picture id="leasing-tour-lanes" data={lanes} points={tourPoints(lanes)} onAsk={ask} headline />
      <Picture id="leasing-tour-capacity" data={capacityPicture(day)} points={[]} onAsk={ask} />
    </>
  )
}

export function TourRosterPage() {
  return (
    <Day page="roster">
      {(d) => (
        <>
          <RosterPictures day={d} />
          <Tours tours={d.tours}>
            {(t) => (
              <div>
                <Heading tour={t} />
                <p className="muted">Meet at {t.meetingPoint}. Contact: {t.contact}.</p>
                {t.flags.map((f) => <Badge key={f} tone="warn">{f}</Badge>)}
                <HostPicker tour={t} property={d.properties.find((p) => p.propertyId === t.propertyId)} />
              </div>
            )}
          </Tours>
          <Card labelledBy="td-cap">
            <h2 id="td-cap">Open capacity</h2>
            {d.capacity.length === 0 ? <p className="muted">No staffed tour times on this day.</p> : (
              <dl>{d.capacity.map((c) => <div key={`${c.propertyId}-${c.startTime}`} className="item-row"><dt>{c.timeLabel}, {c.propertyName}</dt><dd>{c.booked} of {c.capacity} booked{c.hostName ? `, ${c.hostName}` : ''}</dd></div>)}</dl>
            )}
          </Card>
          <p className="muted">{d.note}</p>
        </>
      )}
    </Day>
  )
}

function CheckInForm({ tour }: { tour: TourDayTour }) {
  const save = useCheckIn()
  const [method, setMethod] = useState('CODE')
  const [value, setValue] = useState('')
  const [party, setParty] = useState(String(tour.partySize))
  return (
    <div className="form-flow">
      <SelectField label="Confirm by" value={method} options={[{ value: 'CODE', label: 'Booking reference' }, { value: 'CONTACT', label: 'Email address' }]} onChange={(v) => { setMethod(v); setValue('') }} />
      <Field label={method === 'CODE' ? 'Reference (first 8 characters)' : 'Email address they booked with'} value={value} onChange={(e) => setValue(e.target.value)} />
      <SelectField label="People arriving" value={party} options={PARTY_OPTIONS} onChange={setParty} />
      <Button icon={Check} disabled={save.isPending || !value} onClick={() => save.mutate({ id: tour.id, body: { method, value, partySize: Number(party) } })}>Check in</Button>
      <Failed error={save.error} />
    </div>
  )
}

function WalkInForm({ properties }: { properties: readonly TourDayProperty[] }) {
  const save = useWalkIn()
  const [propertyId, setProperty] = useState(properties[0]?.propertyId ?? '')
  const [givenName, setName] = useState('')
  const [email, setEmail] = useState('')
  const [followUp, setFollowUp] = useState('NONE')
  const [phone, setPhone] = useState('')
  const [party, setParty] = useState('1')
  const [consent, setConsent] = useState(false)
  return (
    <Card labelledBy="td-walk">
      <h2 id="td-walk">Add a walk-in</h2>
      <div className="form-flow">
        <SelectField label="Property" value={propertyId} options={properties.map((p) => ({ value: p.propertyId, label: p.name }))} onChange={setProperty} />
        <Field label="Given name" value={givenName} onChange={(e) => setName(e.target.value)} />
        <Field label="Email address" type="email" value={email} onChange={(e) => setEmail(e.target.value)} />
        <SelectField label="Follow up by" value={followUp} options={[{ value: 'NONE', label: 'No follow-up' }, { value: 'EMAIL', label: 'Email' }, { value: 'PHONE', label: 'Phone' }]} onChange={setFollowUp} />
        {followUp === 'PHONE' && <Field label="Phone number" type="tel" value={phone} onChange={(e) => setPhone(e.target.value)} />}
        <SelectField label="Party size" value={party} options={PARTY_OPTIONS} onChange={setParty} />
        <Tick label="They agreed to these details being kept for this visit and the follow-up they chose" checked={consent} onChange={setConsent} />
        <Button icon={UserPlus} disabled={save.isPending || !consent || !givenName || !email}
          onClick={() => save.mutate({ propertyId, givenName, email, phone: phone || null, followUp, partySize: Number(party), consent }, { onSuccess: () => { setName(''); setEmail(''); setPhone(''); setConsent(false) } })}>Add and check in</Button>
        <p className="muted">No government ID is asked for or kept.</p>
        <Failed error={save.error} />
      </div>
    </Card>
  )
}

export function TourCheckInPage() {
  return (
    <Day page="checkIn">
      {(d) => (
        <>
          <DayPicture id="leasing-tour-arrivals" data={arrivalRingPicture(d.tours)} />
          <Tours tours={d.tours.filter((t) => t.status !== 'CANCELLED')}>
            {(t) => (
              <div>
                <Heading tour={t} />
                {t.arrivedAtUtc ? <p><Badge tone="good">Checked in</Badge> Party of {t.arrivedParty}.</p> : t.canCheckIn ? <CheckInForm tour={t} /> : <p className="muted">Check-in is on the day of the tour.</p>}
              </div>
            )}
          </Tours>
          {d.date === d.today && <WalkInForm properties={d.properties} />}
        </>
      )}
    </Day>
  )
}

function Stops({ kind, empty, page }: { kind: 'STOP' | 'TOPIC'; empty: string; page: 'route' | 'points' }) {
  return (
    <Day page={page}>
      {(d) => (
        <>
          {d.properties.map((p) => {
            const stops = p.stops.filter((s) => s.kind === kind)
            return (
              <Fragment key={p.propertyId}>
              {kind === 'STOP' && <DayPicture id={`leasing-tour-route-${p.propertyId}`} data={routeJourneyPicture(p)} />}
              <Card labelledBy={`ts-${p.propertyId}`}>
                <h2 id={`ts-${p.propertyId}`}>{p.name}</h2>
                {stops.length === 0 ? <p className="muted">{empty}</p> : (
                  <>
                    <p className="muted">Version {p.routeVersion}, reviewed {p.reviewedOn ? formatDay(p.reviewedOn) : 'not recorded'}. Meet at {p.meetingPoint}.</p>
                    <ol className="family-tasks">
                      {stops.map((s, i) => (
                        <li key={s.name} id={kind === 'STOP' ? stopRowId(p.propertyId, i) : undefined} className="family-task"><div>
                          <strong>{s.name}</strong> {s.closed && <Badge tone="warn">Closed</Badge>} {s.needsLiveCheck && <Badge tone="warn">Check before saying</Badge>}
                          <p>{s.points}</p>
                          {s.closed && <p className="muted">{s.closed} {s.alternative}</p>}
                        </div></li>
                      ))}
                    </ol>
                    {kind === 'STOP' && <p className="muted">{p.accessText}</p>}
                  </>
                )}
              </Card>
              </Fragment>
            )
          })}
        </>
      )}
    </Day>
  )
}

export const TourRoutePage = () => <Stops page="route" kind="STOP" empty="This property has no approved route yet." />
export const TourPointsPage = () => <Stops page="points" kind="TOPIC" empty="This property has no approved talking points yet." />

function CredentialItem({ tour }: { tour: TourDayTour }) {
  const save = useCredential()
  const c = tour.credential
  return (
    <div>
      <Heading tour={tour} />
      {c && <p><Badge tone={c.state === 'ACTIVE' ? 'good' : 'neutral'}>{c.stateLabel}</Badge> {c.masked}, {c.windowText}.</p>}
      <details>
        <summary>{tour.eligibility.every((e) => e.passed) ? 'All checks pass' : 'Not eligible: staffed tour'}</summary>
        <ul>{tour.eligibility.map((e) => <li key={e.code}>{e.passed ? 'Passed' : 'Not passed'}: {e.label}. {e.detail}</li>)}</ul>
      </details>
      <div className="item-row">
        {tour.canIssue && <Button icon={KeyRound} disabled={save.isPending} onClick={() => save.mutate({ id: tour.id, body: { action: 'ISSUE' } })}>Issue credential</Button>}
        {c && c.state !== 'REVOKED' && <Button icon={CircleSlash} variant="secondary" disabled={save.isPending} onClick={() => save.mutate({ id: tour.id, body: { action: 'REVOKE' } })}>Cancel credential</Button>}
      </div>
      <Failed error={save.error} />
    </div>
  )
}

export function TourCredentialPage() {
  return <Day page="credential">{(d) => <><p className="muted">{d.credentialNote}</p><DayPicture id="leasing-tour-checks" data={eligibilityTilesPicture(d.tours.filter((t) => t.status !== 'CANCELLED'))} /><Tours tours={d.tours.filter((t) => t.status !== 'CANCELLED' || t.credential)}>{(t) => <CredentialItem tour={t} />}</Tours></>}</Day>
}

export function TourEventsPage() {
  return (
    <Day page="events">
      {(d) => (
        <>
        <DayPicture id="leasing-tour-events" data={entryTimelinePicture(d.tours)} />
        <Tours tours={d.tours.filter((t) => t.credential)} empty="No credential on this day.">
          {(t) => (
            <div>
              <Heading tour={t} />
              <p><strong>{t.credential!.eventSummary}</strong></p>
              <ul>{t.credential!.events.map((e) => <li key={`${e.kind}-${e.atUtc}`}>{e.label}, {e.resource}, {when(e.atUtc)}</li>)}</ul>
              <p><LinkButton icon={TriangleAlert} variant="secondary" to={tourDayRoute('exception', d.date)}>Tell the property team</LinkButton></p>
            </div>
          )}
        </Tours>
        </>
      )}
    </Day>
  )
}

function ReadinessForm({ d, property }: { d: TourDay; property: TourDayProperty }) {
  const save = useReadiness()
  const [failed, setFailed] = useState<readonly string[]>([])
  const [unit, setUnit] = useState(property.readiness?.substituteUnit ?? '')
  const [note, setNote] = useState(property.readiness?.note ?? '')
  const r = property.readiness
  return (
    <Card labelledBy={`tr-${property.propertyId}`}>
      <h2 id={`tr-${property.propertyId}`}>{property.name}</h2>
      {r ? <p><Badge tone={r.passed ? 'good' : 'warn'}>{r.passed ? 'Ready' : 'Not ready'}</Badge> Checked by {r.by}.{r.failed.length > 0 ? ` Failed: ${r.failed.join(', ')}.` : ''}{r.substituteUnit ? ` Show ${r.substituteUnit}.` : ''}</p>
        : <p className="muted">Not checked for this day.</p>}
      {d.date >= d.today && (
        <div className="form-flow">
          <fieldset><legend>Tick anything that fails</legend>
            {d.readinessItems.map((i) => <Tick key={i.code} label={i.label} checked={failed.includes(i.code)} onChange={(on) => setFailed(on ? [...failed, i.code] : failed.filter((x) => x !== i.code))} />)}
          </fieldset>
          <SelectField label="Substitute model unit" value={unit} emptyLabel="None" options={property.units.map((u) => ({ value: u, label: u }))} onChange={setUnit} />
          <Field label="Note" maxLength={300} value={note} onChange={(e) => setNote(e.target.value)} />
          <Button icon={Save} disabled={save.isPending} onClick={() => save.mutate({ propertyId: property.propertyId, date: d.date, failed: [...failed], substituteUnit: unit || null, note: note || null })}>Save check</Button>
          <Failed error={save.error} />
        </div>
      )}
      <p className="muted">Ready to tour does not mean a unit is available to lease.</p>
    </Card>
  )
}

export function TourReadinessPage() {
  return <Day page="readiness">{(d) => <>{d.properties.map((p) => (
    <div key={p.propertyId} id={propertyRowId(p.propertyId)}>
      <DayPicture id={`leasing-tour-ready-${p.propertyId}`} data={readinessRingPicture(p, d.readinessItems)} />
      <ReadinessForm d={d} property={p} />
    </div>
  ))}</>}</Day>
}

function OutcomeForm({ d, tour }: { d: TourDay; tour: TourDayTour }) {
  const save = useTourOutcome()
  const [attended, setAttended] = useState('yes')
  const [shown, setShown] = useState('')
  const [questions, setQuestions] = useState('')
  const [interest, setInterest] = useState('')
  const [reason, setReason] = useState('UNKNOWN')
  const [followUp, setFollowUp] = useState(false)
  const [impression, setImpression] = useState('')
  const came = tour.arrivedAtUtc !== null || attended === 'yes'
  return (
    <div className="form-flow">
      {tour.arrivedAtUtc === null && <SelectField label="Did they come?" value={attended} options={[{ value: 'yes', label: 'Yes' }, { value: 'no', label: 'No' }]} onChange={setAttended} />}
      {came ? (
        <>
          <Field label="Options shown" maxLength={300} value={shown} onChange={(e) => setShown(e.target.value)} />
          <Field label="Their questions (in their words)" maxLength={300} value={questions} onChange={(e) => setQuestions(e.target.value)} />
          <SelectField label="Interest they stated" value={interest} emptyLabel="Not said" options={options(d.interests)} onChange={setInterest} />
        </>
      ) : <SelectField label="Reason" value={reason} options={options(d.noShowReasons)} onChange={setReason} />}
      {tour.followUp !== 'NONE' && <Tick label="They asked for a follow-up" checked={followUp} onChange={setFollowUp} />}
      <Field label="Your impression (kept apart from what they said)" maxLength={300} value={impression} onChange={(e) => setImpression(e.target.value)} />
      <Button icon={Save} disabled={save.isPending} onClick={() => save.mutate({ id: tour.id, body: { attended: came, shown: shown || null, questions: questions || null, interest: interest || null, reason: came ? null : reason, followUpRequested: followUp, impression: impression || null } })}>Save outcome</Button>
      <Failed error={save.error} />
    </div>
  )
}

export function TourOutcomePage() {
  return (
    <Day page="outcome">
      {(d) => (
        <>
        <DayPicture id="leasing-tour-outcomes" data={outcomeSplitPicture(d.tours)} />
        <Tours tours={d.tours.filter((t) => t.status !== 'CANCELLED')}>
          {(t) => (
            <div>
              <Heading tour={t} />
              {t.outcome ? (
                <>
                  {t.outcome.shown && <p>Shown: {t.outcome.shown}</p>}
                  {t.outcome.questions && <p>Asked: {t.outcome.questions}</p>}
                  {t.outcome.interestLabel && <p>Interest: {t.outcome.interestLabel}</p>}
                  {t.outcome.reasonLabel && <p>Reason: {t.outcome.reasonLabel}</p>}
                  {t.outcome.followUpRequested && <p><Badge tone="warn">Asked for a follow-up</Badge></p>}
                  {t.outcome.impression && <p className="muted">Host impression: {t.outcome.impression}</p>}
                </>
              ) : t.canRecord ? <OutcomeForm d={d} tour={t} /> : <p className="muted">Record it on or after the day.</p>}
            </div>
          )}
        </Tours>
        </>
      )}
    </Day>
  )
}

function Move({ tour, label }: { tour: TourDayTour; label: string }) {
  const save = useTourMove()
  const [open, setOpen] = useState(false)
  const [slot, setSlot] = useState('')
  const q = useTourSlots(open ? tour.propertyId : '')
  const slots = q.data?.data.slots ?? []
  return (
    <div className="form-flow">
      <Button icon={CalendarPlus} variant="secondary" aria-expanded={open} onClick={() => setOpen(!open)}>{label}</Button>
      {open && (
        <>
          <SelectField label="New time" value={slot} emptyLabel={q.isPending ? 'Loading…' : slots.length === 0 ? 'No open times' : 'Choose a time'}
            options={slots.map((s) => ({ value: `${s.date} ${s.startTime}`, label: `${s.dayLabel} ${s.timeLabel} (${s.placesLeft} left)` }))} onChange={setSlot} />
          <Button icon={Save} disabled={save.isPending || !slot} onClick={() => save.mutate({ id: tour.id, body: { slotDate: slot.split(' ')[0]!, startTime: slot.split(' ')[1]! } }, { onSuccess: () => setOpen(false) })}>Save new time</Button>
        </>
      )}
      <Failed error={save.error} />
    </div>
  )
}

function Messages({ tour, d }: { tour: TourDayTour; d: TourDay }) {
  const save = useTourMessage()
  const label = (code: string) => d.messageKinds.find((k) => k.code === code)?.label ?? code
  return (
    <>
      <ul>{tour.messages.map((m) => <li key={`${m.kindLabel}-${m.atUtc}`}>{m.kindLabel} by {m.channel.toLowerCase()}, {when(m.atUtc)}. {m.delivery}.</li>)}</ul>
      {tour.followUp === 'NONE' ? <p className="muted">They asked for no follow-up, so nothing is sent.</p> : (
        <div className="item-row">{tour.canMessage.map((k) => <Button key={k} icon={Send} variant="secondary" disabled={save.isPending} onClick={() => save.mutate({ id: tour.id, body: { kind: k } })}>{label(k)}</Button>)}</div>
      )}
      <Failed error={save.error} />
    </>
  )
}

export function TourNoShowPage() {
  return (
    <Day page="noShow">
      {(d) => (
        <>
          <DayPicture id="leasing-tour-attempts" data={messageTimelinePicture(d.missed, 'Contact attempts')} />
          <Tours tours={d.missed} empty="No missed or cancelled tour is waiting.">
            {(t) => (
              <div>
                <Heading tour={t} />
                <p className="muted">{t.dayLabel}.{t.outcome?.reasonLabel ? ` Reason: ${t.outcome.reasonLabel}.` : ''}</p>
                <Messages tour={t} d={d} />
                {t.canMove && <Move tour={t} label="Book a new time" />}
              </div>
            )}
          </Tours>
          <p className="muted">At most two offers of a new time are recorded for one person, and none after they ask for no follow-up.</p>
        </>
      )}
    </Day>
  )
}

export function TourMessagesPage() {
  return (
    <Day page="messages">
      {(d) => (
        <>
          <DayPicture id="leasing-tour-messages" data={messageTimelinePicture(d.tours, 'Messages by day')} />
          <Tours tours={d.tours}>
            {(t) => (
              <div>
                <Heading tour={t} />
                <p className="muted">Meet at {t.meetingPoint}.</p>
                <Messages tour={t} d={d} />
                {t.canMove && t.status === 'BOOKED' && <Move tour={t} label="Move tour" />}
              </div>
            )}
          </Tours>
          <p className="muted">Each visitor is messaged on their own. Messages are recorded here and never sent.</p>
        </>
      )}
    </Day>
  )
}

function CloseException({ id }: { id: string }) {
  const save = useCloseException()
  const [resolution, setResolution] = useState('')
  return (
    <div className="form-flow">
      <Field label="What was done" maxLength={300} value={resolution} onChange={(e) => setResolution(e.target.value)} />
      <Button icon={Check} disabled={save.isPending || !resolution} onClick={() => save.mutate({ id, body: { resolution } })}>Close</Button>
      <Failed error={save.error} />
    </div>
  )
}

export function TourExceptionPage() {
  return (
    <Day page="exception">
      {(d) => <Exceptions d={d} />}
    </Day>
  )
}

function Exceptions({ d }: { d: TourDay }) {
  const raise = useRaiseException()
  const [tourId, setTour] = useState('')
  const [reason, setReason] = useState('LATE_HOST')
  const [note, setNote] = useState('')
  return (
    <>
      {d.properties.map((p) => p.emergencyText && <Banner key={p.propertyId} kind="danger" title={`Emergencies, ${p.name}`}><p>{p.emergencyText}</p></Banner>)}
      <Card labelledBy="te-new">
        <h2 id="te-new">Raise an exception</h2>
        <div className="form-flow">
          <SelectField label="Tour" value={tourId} emptyLabel="Choose a tour" options={d.tours.map((t) => ({ value: t.id, label: `${t.timeLabel}, ${t.givenName}` }))} onChange={setTour} />
          <SelectField label="Reason" value={reason} options={options(d.exceptionReasons)} onChange={setReason} />
          <Field label="Note (seen only by tour staff)" maxLength={300} value={note} onChange={(e) => setNote(e.target.value)} />
          <Button icon={TriangleAlert} disabled={raise.isPending || !tourId} onClick={() => raise.mutate({ id: tourId, body: { reason, note: note || null } }, { onSuccess: () => setNote('') })}>Raise</Button>
          <Failed error={raise.error} />
        </div>
      </Card>
      <DayPicture id="leasing-tour-exceptions" data={exceptionSplitPicture(d.exceptions)} />
      {d.exceptions.length === 0 ? <p className="muted">No exceptions.</p> : (
        <ul className="family-tasks">
          {d.exceptions.map((x) => (
            <li key={x.id} id={exceptionRowId(x.id)} className="family-task"><div>
              <strong>{x.reasonLabel}, {x.givenName}</strong> <Badge tone={x.open ? 'warn' : 'good'}>{x.open ? 'Open' : 'Closed'}</Badge>
              <p className="muted">{x.propertyName}, {formatDay(x.date)}. Owner: {x.mine ? 'you' : x.owner}.</p>
              {x.note && <p>{x.note}</p>}
              {x.resolution && <p>Done: {x.resolution}</p>}
              {x.open && <CloseException id={x.id} />}
            </div></li>
          ))}
        </ul>
      )}
    </>
  )
}

function Closeout({ d, property }: { d: TourDay; property: TourDayProperty }) {
  const save = useCloseDay()
  const [note, setNote] = useState('')
  const c = property.closeout
  const figures: readonly (readonly [string, number])[] = [
    ['Took place', c.attended], ['Not attended', c.noShow], ['Cancelled', c.cancelled], ['Moved', c.moved], ['Without an outcome', c.unrecorded],
    ['Open exceptions', c.openExceptions], ['Follow-ups asked for', c.followUps], ['Credentials to cancel', c.credentialsToCheck],
  ]
  return (
    <Card labelledBy={`tc-${property.propertyId}`}>
      <h2 id={`tc-${property.propertyId}`}>{property.name}</h2>
      <dl>{figures.map(([label, n]) => <div key={label} className="item-row"><dt>{label}</dt><dd>{n}</dd></div>)}</dl>
      {c.closedBy ? <p><Badge tone="good">Closed</Badge> by {c.closedBy}.{c.note ? ` ${c.note}` : ''}</p> : c.canClose ? (
        <div className="form-flow">
          <Field label="Handover note" maxLength={300} value={note} onChange={(e) => setNote(e.target.value)} />
          <Button icon={Check} disabled={save.isPending} onClick={() => save.mutate({ propertyId: property.propertyId, date: d.date, note: note || null })}>Close the day</Button>
          <Failed error={save.error} />
        </div>
      ) : <p className="muted">{d.date > d.today ? 'A day is closed on or after it.' : 'Record every outcome before closing.'}</p>}
    </Card>
  )
}

export function TourCloseoutPage() {
  return <Day page="closeout">{(d) => <>{d.properties.map((p) => (
    <div key={p.propertyId} id={propertyRowId(p.propertyId)}>
      <DayPicture id={`leasing-tour-close-${p.propertyId}`} data={closeoutSplitPicture(p)} />
      <Closeout d={d} property={p} />
    </div>
  ))}</>}</Day>
}

/** LE01-09: the prospect's own self-guided check. Nothing here opens a door. */
export function LeasingSelfGuidedPage() {
  const signedIn = !!useSession()
  const q = useSelfGuided()
  const ask = useHelpAboutPictures()
  if (!signedIn)
    return (
      <Banner kind="info" title="Verify to check a self-guided visit" action={<LinkButton icon={LogIn} to="/leasing/sign-in">Verify to continue</LinkButton>}>
        <p>Self-guided visits are only for a verified visitor. A staffed tour needs no account.</p>
      </Banner>
    )
  if (q.isPending) return <Skeleton height="10rem" />
  if (q.isError || !q.data)
    return <Banner kind="warning" title="This page could not load" action={<Button icon={RefreshCw} variant="secondary" onClick={() => void q.refetch()}>Try again</Button>}><p>The server could not be reached.</p></Banner>
  const d = q.data.data
  return (
    <>
      {d.steps.length > 0 && <Picture id="leasing-self-how" data={howFlowPicture(d.steps)} points={[]} onAsk={ask} />}
      <Card labelledBy="sg-how">
        <h2 id="sg-how">How it works</h2>
        <ol>{d.steps.map((s) => <li key={s}>{s}</li>)}</ol>
        <p>{d.fallback}</p>
        <p className="muted">{d.note}</p>
      </Card>
      {d.tours.length === 0 && <p className="muted">No upcoming tour to check.</p>}
      {d.tours.map((t, i) => (
        <Fragment key={`${t.propertyName}-${t.dayLabel}-${t.timeLabel}`}>
        {t.checks.length > 0 && <Picture id={`leasing-self-${i}`} data={checksRingPicture(t)} points={[]} onAsk={ask} />}
        <Card labelledBy={`sg-${i}`}>
          <h2 id={`sg-${i}`}>{t.propertyName}, {t.dayLabel} {t.timeLabel}</h2>
          <p><Badge tone={t.eligible ? 'good' : 'neutral'}>{t.eligible ? 'Eligible' : 'Staffed tour'}</Badge>{t.masked ? ` Credential ${t.masked}: ${t.credentialStateLabel}.` : ' No credential issued.'}</p>
          <ul>{t.checks.map((c) => <li key={c.code}>{c.passed ? 'Passed' : 'Not passed'}: {c.label}</li>)}</ul>
        </Card>
        </Fragment>
      ))}
    </>
  )
}
