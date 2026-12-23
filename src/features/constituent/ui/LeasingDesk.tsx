import { useMutation } from '@tanstack/react-query'
import { recordLostLead } from '../../../shared/api/askEndpoints'
import { useState, type ReactNode } from 'react'
import { useSearchParams } from 'react-router'
import { isApiError } from '../../../shared/api/errors'
import { ThreadToggle } from '../../../shared/threads/ui/ThreadPanel'
import type { DeskEscalation, DeskInbox, DeskLeadCard, DeskLeadSummary, DeskTourRow } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button, LinkButton } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Field, SelectField } from '../../../shared/ui/Field'
import { Ban, CalendarPlus, Check, CircleSlash, Eye, RefreshCw, Save, Send, UserPlus } from '../../../shared/ui/icons'
import { newId } from '../../../shared/data/newId'
import { Skeleton } from '../../../shared/ui/Skeleton'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useHelpAboutPictures } from '../../../shared/visual/ui/useHelpAboutPictures'
import {
  activityTimelinePicture, contactRowId, contactTilesPicture, contactTimelinePicture, deskTourRowId, escalationRowId, escalationSplitPicture, inboxSplitPicture, leadRowId, measureBarsPicture,
  measureRowId, nextStepCalendarPicture, ownerTilesPicture, queueTimelinePicture, savedRowId, shareTilesPicture, stageTilesPicture, tourCalendarPicture,
} from '../domain/leasingDeskPictures'
import { formatDay } from '../domain/familyTasks'
import { deskRoute, filterLeads, LEAD_FILTERS, measureText, queueOf, type DESK_SLUGS, type LeadFilter } from '../domain/leasingDesk'
import { usd } from '../domain/leasingSupport'
import {
  useDeskActivity, useDeskBook, useDeskContact, useDeskEscalations, useDeskHandle, useDeskLead, useDeskLeads, useDeskMatch, useDeskNextStep, useDeskOwner, useDeskQuality, useDeskShare,
  useDeskShareCard, useDeskStepDone, useDeskTourChange, useDeskTours,
} from '../hooks/useLeasingDesk'
import { useTourSlots } from '../hooks/useLeasingPublic'

const day = (iso: string) => formatDay(iso.slice(0, 10))
const options = (list: readonly { code: string; label: string }[]) => list.map((c) => ({ value: c.code, label: c.label }))

function Failed({ error }: { error: unknown }) {
  if (!error) return null
  const fields = isApiError(error) ? Object.values(error.fieldErrors ?? {}).flat() : []
  return <p role="alert" className="field__error">{fields.length > 0 ? fields.join(' ') : isApiError(error) ? error.message : 'That did not work and nothing was saved.'}</p>
}

interface Query<T> { isPending: boolean; isError: boolean; error: unknown; data?: { data: T }; refetch: () => unknown }

/** Loading, failure and the answer, the same way on every desk page. */
function Load<T>({ q, children }: { q: Query<T>; children: (d: T) => ReactNode }) {
  if (q.isPending) return <Skeleton height="8rem" />
  if (q.isError || !q.data)
    return (
      <Banner kind="warning" title="This could not load" action={<Button icon={RefreshCw} variant="secondary" onClick={() => void q.refetch()}>Try again</Button>}>
        <p>{isApiError(q.error) && q.error.code === 'forbidden' ? 'Only a leasing consultant has these pages.' : 'The server could not be reached. Nothing was changed.'}</p>
      </Banner>
    )
  return <>{children(q.data.data)}</>
}

const Badge = ({ tone, children }: { tone: 'good' | 'warn' | 'neutral'; children: ReactNode }) => <span className={`family-badge family-badge--${tone}`}>{children}</span>

function LeadRow({ lead, to, label = 'Open', children }: { lead: DeskLeadSummary; to: keyof typeof DESK_SLUGS; label?: string; children?: ReactNode }) {
  return (
    <li id={leadRowId(lead.id)} className="family-task">
      <div>
        <strong>{lead.givenName}</strong> <Badge tone={lead.contacted ? 'good' : 'warn'}>{lead.contacted ? 'Replied' : 'Not replied'}</Badge>
        <p className="muted">{lead.propertyName}. {lead.sources.join(', ')}, first {day(lead.firstAtUtc)}. {lead.owner ? `Owner: ${lead.mine ? 'you' : lead.owner}.` : 'No owner.'}</p>
        {lead.nextStep && <p className="muted">Next: {lead.nextStep}{lead.nextDueOn ? `, due ${formatDay(lead.nextDueOn)}` : ''}.</p>}
        {children}
      </div>
      <div className="family-task__when"><LinkButton icon={Eye} variant="secondary" to={deskRoute(to, lead.id)}>{label}</LinkButton></div>
    </li>
  )
}

export function DeskInboxPage() {
  const ask = useHelpAboutPictures()
  const q = useDeskLeads()
  const [filter, setFilter] = useState<LeadFilter>('all')
  return (
    <Load q={q}>
      {(d) => (
        <>
          <div className="form-flow"><SelectField label="Show" value={filter} options={options(LEAD_FILTERS)} onChange={(v) => setFilter(v as LeadFilter)} /></div>
          <Picture id="leasing-desk-inbox" data={inboxSplitPicture(filterLeads(d.leads, filter))} points={[]} onAsk={ask} />
          <ul className="family-tasks">{filterLeads(d.leads, filter).map((l) => <LeadRow key={l.id} lead={l} to="context" />)}</ul>
          {filterLeads(d.leads, filter).length === 0 && <p className="muted">No leads here.</p>}
          <p className="muted">{d.note}</p>
        </>
      )}
    </Load>
  )
}

export function DeskQueuePage() {
  const ask = useHelpAboutPictures()
  const q = useDeskLeads()
  return (
    <Load q={q}>
      {(d) => {
        const queue = queueOf(d.leads)
        return (
          <>
            {queue.length === 0 && <Banner kind="info" title="Nothing is waiting"><p>No lead needs a person right now.</p></Banner>}
            <Picture id="leasing-desk-queue" data={queueTimelinePicture(queue)} points={[]} onAsk={ask} />
            <ol className="family-tasks">{queue.map((l) => <LeadRow key={l.id} lead={l} to="timeline"><p><strong>Why: </strong>{l.queueReason}</p></LeadRow>)}</ol>
            <p className="muted">Ordered by rule: no reply past {d.responseHours} hours, a tour in two days, a passed tour, a step due, a quiet application, then new. Oldest first. People who asked for no follow-up are not queued.</p>
          </>
        )
      }}
    </Load>
  )
}

export function DeskApplicationPage() {
  const ask = useHelpAboutPictures()
  const q = useDeskLeads()
  return (
    <Load q={q}>
      {(d) => {
        const applying = d.leads.filter((l) => l.applicationStage)
        return (
          <>
            {applying.length === 0 && <Banner kind="info" title="No applications"><p>No lead at your properties has started an application.</p></Banner>}
            <Picture id="leasing-desk-stages" data={stageTilesPicture(applying)} points={[]} onAsk={ask} />
            <ul className="family-tasks">{applying.map((l) => <LeadRow key={l.id} lead={l} to="timeline"><p><Badge tone="neutral">{l.applicationStageLabel}</Badge></p></LeadRow>)}</ul>
            <p className="muted">Screening detail, documents and the reasons for a decision stay in the application system.</p>
          </>
        )
      }}
    </Load>
  )
}

/** Picks the lead a page is about, kept in the address, and draws its card. */
function ForLead({ children }: { children: (card: DeskLeadCard) => ReactNode }) {
  const q = useDeskLeads()
  return <Load q={q}>{(d) => <Chosen inbox={d}>{children}</Chosen>}</Load>
}

function useChosen(inbox: DeskInbox) {
  const [params, setParams] = useSearchParams()
  const leadId = inbox.leads.find((l) => l.id === params.get('lead'))?.id ?? inbox.leads[0]?.id ?? ''
  return [leadId, (id: string) => setParams({ lead: id }, { replace: true, preventScrollReset: true })] as const
}

const leadOptions = (leads: readonly DeskLeadSummary[]) => leads.map((l) => ({ value: l.id, label: `${l.givenName}, ${l.propertyName}` }))

function Chosen({ inbox, children }: { inbox: DeskInbox; children: (card: DeskLeadCard) => ReactNode }) {
  const [leadId, choose] = useChosen(inbox)
  const card = useDeskLead(leadId)
  if (!leadId) return <Banner kind="info" title="No leads"><p>There are no leads at your properties.</p></Banner>
  return (
    <>
      <div className="form-flow"><SelectField label="Lead" value={leadId} options={leadOptions(inbox.leads)} onChange={choose} /></div>
      <Load q={card}>{(c) => <div key={c.lead.id}>{children(c)}<ThreadToggle base="/leasing/team" subjectType="LEASING_LEAD" subjectId={c.lead.id} /></div>}</Load>
    </>
  )
}

export function DeskContextPage() {
  const ask = useHelpAboutPictures()
  return (
    <ForLead>
      {(c) => (
        <>
        <Picture id="leasing-desk-context" data={contactTilesPicture(c)} points={[]} onAsk={ask} />
        <Card labelledBy="dc-h">
          <h2 id="dc-h">{c.lead.givenName}, {c.lead.propertyName}</h2>
          <p><Badge tone={c.allowedChannels.length === 0 ? 'warn' : 'good'}>{c.allowedChannels.length === 0 ? 'No follow-up' : 'May be contacted'}</Badge> {c.consentText}</p>
          <p className="muted">{c.emailShown}{c.phone ? `, ${c.phone}` : ''}. Marketing messages: {c.marketingOptIn ? 'opted in' : 'not opted in'}.</p>
          <dl>{c.facts.map((f) => <div key={`${f.label}-${f.value}`} className="item-row"><dt>{f.label} <Badge tone={f.verified ? 'good' : 'neutral'}>{f.verified ? 'Recorded' : 'Stated by them'}</Badge></dt><dd>{f.value}</dd></div>)}</dl>
          <p className="muted">{c.note}</p>
        </Card>
        </>
      )}
    </ForLead>
  )
}

function Timeline({ card }: { card: DeskLeadCard }) {
  return (
    <ul className="family-tasks">
      {card.timeline.map((t, i) => (
        <li key={`${t.atUtc}-${t.kind}-${t.title}`} id={contactRowId(i)} className="family-task">
          <div><strong>{t.title}</strong><p className="muted">{day(t.atUtc)}. {t.source}.{t.detail ? ` ${t.detail}` : ''}</p></div>
        </li>
      ))}
    </ul>
  )
}

function ContactForm({ card }: { card: DeskLeadCard }) {
  const save = useDeskContact()
  const [direction, setDirection] = useState(card.allowedChannels.length > 0 ? 'OUT' : 'IN')
  const [channel, setChannel] = useState('')
  const [category, setCategory] = useState('INQUIRY_REPLY')
  const [note, setNote] = useState('')
  // One reference per contact: saving twice after a lost answer records it once.
  const [requestId, setRequestId] = useState(() => newId())
  const channels = direction === 'OUT' ? card.channels.filter((c) => card.allowedChannels.includes(c.code)) : card.channels
  const picked = channels.some((c) => c.code === channel) ? channel : (channels[0]?.code ?? '')
  return (
    <Card labelledBy="dr-h">
      <h2 id="dr-h">Record a contact</h2>
      <div className="form-flow">
        <SelectField label="Who got in touch?" value={direction} options={[{ value: 'OUT', label: 'I contacted them' }, { value: 'IN', label: 'They contacted us' }]} onChange={setDirection} />
        <SelectField label="How" value={picked} options={options(channels)} onChange={setChannel} />
        <SelectField label="About" value={category} options={options(card.categories)} onChange={setCategory} />
        <Field label="Note (optional)" maxLength={300} value={note} onChange={(e) => setNote(e.target.value)} />
        <Button icon={Save} disabled={save.isPending || !picked} onClick={() => save.mutate(
          { leadId: card.lead.id, body: { requestId, channel: picked, direction, category, note: note || null } },
          { onSuccess: () => { setNote(''); setRequestId(newId()) } })}>Save</Button>
        {!picked && <p className="muted">They asked for no follow-up, so only a contact from them can be recorded.</p>}
        {save.isSuccess && <p role="status">Saved in the lead record. Nothing was sent.</p>}
        <Failed error={save.error} />
      </div>
    </Card>
  )
}

export function DeskTimelinePage() {
  const ask = useHelpAboutPictures()
  return <ForLead>{(c) => <><ContactForm card={c} /><Picture id="leasing-desk-timeline" data={contactTimelinePicture(c)} points={[]} onAsk={ask} /><Timeline card={c} /></>}</ForLead>
}

function StepForms({ card }: { card: DeskLeadCard }) {
  const set = useDeskNextStep()
  const done = useDeskStepDone()
  const [code, setCode] = useState('CALL_BACK')
  const [dueOn, setDueOn] = useState(card.today)
  const [outcome, setOutcome] = useState('DONE')
  return (
    <Card labelledBy="dn-h">
      <h2 id="dn-h">Next step for {card.lead.givenName}</h2>
      {card.lead.nextStep ? (
        <div className="form-flow">
          <p><strong>{card.lead.nextStep}</strong>{card.lead.nextDueOn ? `, due ${formatDay(card.lead.nextDueOn)}` : ''}. Owner: {card.lead.mine ? 'you' : (card.lead.owner ?? 'nobody')}.</p>
          <SelectField label="How did it go?" value={outcome} options={options(card.outcomes)} onChange={setOutcome} />
          <Button icon={Check} disabled={done.isPending} onClick={() => done.mutate({ leadId: card.lead.id, body: { outcome, version: card.version } })}>Finish</Button>
        </div>
      ) : <p className="muted">No next step yet.</p>}
      <div className="form-flow">
        <SelectField label={card.lead.nextStep ? 'Replace it with' : 'Next step'} value={code} options={options(card.nextSteps)} onChange={setCode} />
        <Field label="Due" type="date" min={card.today} max={card.latestDueOn} value={dueOn} onChange={(e) => setDueOn(e.target.value)} />
        <Button icon={Save} disabled={set.isPending} onClick={() => set.mutate({ leadId: card.lead.id, body: { code, dueOn: dueOn || null, version: card.version } })}>Save</Button>
        <Failed error={set.error ?? done.error} />
      </div>
    </Card>
  )
}

const LOSS_REASONS = [
  { value: 'PRICE', label: 'Price' }, { value: 'LOCATION', label: 'Location' }, { value: 'NO_REPLY', label: 'No reply from them' },
  { value: 'CHOSE_ELSEWHERE', label: 'Chose somewhere else' }, { value: 'PLANS_CHANGED', label: 'Plans changed' }, { value: 'NO_AVAILABILITY', label: 'Nothing available' },
]

/** Why a lead did not go ahead. The Insights lead desk counts these. */
function LostForm({ card }: { card: DeskLeadCard }) {
  const [reason, setReason] = useState('PRICE')
  const send = useMutation({ mutationFn: () => recordLostLead(card.lead.id, reason) })
  return (
    <Card labelledBy="dl-h">
      <h2 id="dl-h">Did not go ahead?</h2>
      {send.isSuccess ? <p role="status">Recorded.</p> : (
        <div className="form-flow">
          <SelectField label="Why" value={reason} options={LOSS_REASONS} onChange={setReason} />
          <Button icon={Ban} variant="secondary" disabled={send.isPending} onClick={() => send.mutate()}>Record reason</Button>
          <Failed error={send.error} />
        </div>
      )}
    </Card>
  )
}

export function DeskNextStepPage() {
  const ask = useHelpAboutPictures()
  return <ForLead>{(c) => <><Picture id="leasing-desk-next-step" data={nextStepCalendarPicture(c)} points={[]} onAsk={ask} /><StepForms card={c} /><LostForm key={c.lead.id} card={c} /></>}</ForLead>
}

function OwnerForm({ inbox }: { inbox: DeskInbox }) {
  const [leadId, choose] = useChosen(inbox)
  const save = useDeskOwner()
  const [reason, setReason] = useState('TAKING_ON')
  const [colleagueId, setColleague] = useState('')
  const lead = inbox.leads.find((l) => l.id === leadId)
  if (!lead) return null
  const colleagues = inbox.colleagues.filter((c) => c.propertyIds.includes(lead.propertyId))
  const colleague = colleagues.some((c) => c.id === colleagueId) ? colleagueId : (colleagues[0]?.id ?? '')
  const act = (action: string) => save.mutate({ leadId, body: { action, reason, colleagueId: action === 'ASSIGN' ? colleague : null } })
  return (
    <Card labelledBy="do-h">
      <h2 id="do-h">Ownership</h2>
      <div className="form-flow">
        <SelectField label="Lead" value={leadId} options={leadOptions(inbox.leads)} onChange={choose} />
        <p>Owner: <strong>{lead.mine ? 'you' : (lead.owner ?? 'nobody')}</strong></p>
        <SelectField label="Reason" value={reason} options={options(inbox.ownerReasons)} onChange={setReason} />
        {!lead.mine && <Button icon={UserPlus} disabled={save.isPending} onClick={() => act('CLAIM')}>{lead.owner ? 'Take over' : 'Take it on'}</Button>}
        {lead.mine && <Button icon={CircleSlash} variant="secondary" disabled={save.isPending} onClick={() => act('RELEASE')}>Release</Button>}
        {colleagues.length > 0 && <>
          <SelectField label="Colleague" value={colleague} options={colleagues.map((c) => ({ value: c.id, label: c.name }))} onChange={setColleague} />
          <Button icon={Send} variant="secondary" disabled={save.isPending} onClick={() => act('ASSIGN')}>Hand over</Button>
        </>}
        {save.isSuccess && <p role="status">Saved.</p>}
        <Failed error={save.error} />
      </div>
    </Card>
  )
}

export function DeskOwnershipPage() {
  const ask = useHelpAboutPictures()
  const q = useDeskLeads()
  const review = useDeskMatch()
  return (
    <Load q={q}>
      {(d) => (
        <>
          <Picture id="leasing-desk-owners" data={ownerTilesPicture(d.leads)} points={[]} onAsk={ask} />
          <OwnerForm inbox={d} />
          <Card labelledBy="dm-h">
            <h2 id="dm-h">Possible duplicates</h2>
            {d.matches.length === 0 && <p className="muted">None found. Records with the same email address are already one lead.</p>}
            <ul className="family-tasks">
              {d.matches.map((m) => (
                <li key={`${m.leadId}-${m.otherLeadId}`} className="family-task">
                  <div><strong>{m.name} and {m.otherName}</strong><p className="muted">{m.propertyName}. {m.why}{m.decision ? ` Decided: ${m.decision === 'SAME' ? 'the same person' : 'different people'}.` : ''}</p></div>
                  <div className="item-row">
                    <Button icon={Check} variant="secondary" disabled={review.isPending} onClick={() => review.mutate({ leadId: m.leadId, body: { otherLeadId: m.otherLeadId, decision: 'SAME' } })}>Same person</Button>
                    <Button icon={CircleSlash} variant="secondary" disabled={review.isPending} onClick={() => review.mutate({ leadId: m.leadId, body: { otherLeadId: m.otherLeadId, decision: 'DIFFERENT' } })}>Different</Button>
                  </div>
                </li>
              ))}
            </ul>
            <p className="muted">Your decision is recorded. Nothing is merged or deleted.</p>
            <Failed error={review.error} />
          </Card>
        </>
      )}
    </Load>
  )
}

function ShareFor({ card }: { card: DeskLeadCard }) {
  const ask = useHelpAboutPictures()
  const [planCode, setPlan] = useState('')
  const q = useDeskShareCard(card.lead.id, planCode)
  const share = useDeskShare()
  const [requestId, setRequestId] = useState(() => newId())
  return (
    <Load q={q}>
      {(s) => (
        <>
        <Picture id="leasing-desk-share" data={shareTilesPicture(s)} points={[]} onAsk={ask} />
        <Card labelledBy="ds-h">
          <h2 id="ds-h">{s.propertyName}: {s.planName}</h2>
          <div className="form-flow"><SelectField label="Floor plan" value={s.planCode} options={options(s.plans)} onChange={(v) => { setPlan(v); setRequestId(newId()); share.reset() }} /></div>
          <p>{s.monthlyRatePerBed != null ? <><strong>{usd(s.monthlyRatePerBed)}</strong> a month per bed{s.rateAsOf ? `, rate from ${formatDay(s.rateAsOf)}` : ''}. </> : 'No published rate. '}{s.rateBasis}</p>
          <p>{s.termLabel}: <Badge tone="neutral">{s.availabilityLabel}</Badge>{s.openBeds != null ? ` ${s.openBeds} open.` : ''}{s.availabilityAsOf ? ` As of ${formatDay(s.availabilityAsOf)}.` : ''} {s.confidenceLabel}</p>
          {s.costNotes.length > 0 && <ul>{s.costNotes.map((n) => <li key={n}>{n}</li>)}</ul>}
          <p className="muted">{s.note}</p>
          <div className="form-flow">
            <Button icon={Send} disabled={share.isPending || card.allowedChannels.length === 0} onClick={() => share.mutate({ leadId: card.lead.id, body: { requestId, planCode: s.planCode, channel: card.allowedChannels[0] } })}>Record as shared</Button>
            <LinkButton icon={Eye} variant="secondary" to={`/leasing/home/property?property=${encodeURIComponent(s.propertyId)}`}>Public page</LinkButton>
          </div>
          {card.allowedChannels.length === 0 && <p className="muted">They asked for no follow-up.</p>}
          {share.isSuccess && <p role="status">Recorded in the lead record. Nothing was sent.</p>}
          <Failed error={share.error} />
        </Card>
        </>
      )}
    </Load>
  )
}

export function DeskSharePage() {
  return <ForLead>{(c) => <ShareFor card={c} />}</ForLead>
}

/** Choose one of the property's open times. */
function SlotField({ propertyId, value, onChange }: { propertyId: string; value: string; onChange: (v: string) => void }) {
  const q = useTourSlots(propertyId)
  const slots = q.data?.data.slots ?? []
  return <SelectField label="Time" value={value} emptyLabel={q.isPending ? 'Loading…' : slots.length === 0 ? 'No open times' : 'Choose a time'}
    options={slots.map((s) => ({ value: `${s.date} ${s.startTime}`, label: `${s.dayLabel} ${s.timeLabel} (${s.placesLeft} left)` }))} onChange={onChange} />
}
const slotParts = (v: string) => ({ slotDate: v.split(' ')[0] || null, startTime: v.split(' ')[1] ?? null })

function TourItem({ tour }: { tour: DeskTourRow }) {
  const change = useDeskTourChange()
  const [moving, setMoving] = useState(false)
  const [slot, setSlot] = useState('')
  return (
    <li id={deskTourRowId(tour.id)} className="family-task">
      <div>
        <strong>{tour.givenName}, {tour.dayLabel} {tour.timeLabel}</strong> <Badge tone="neutral">{tour.statusLabel}</Badge>
        <p className="muted">{tour.propertyName}. Party of {tour.partySize}{tour.hostName ? `, host ${tour.hostName}` : ''}{tour.accessNeed ? `, access need: ${tour.accessNeed.toLowerCase().replaceAll('_', ' ')}` : ''}.</p>
        {moving && <div className="form-flow">
          <SlotField propertyId={tour.propertyId} value={slot} onChange={setSlot} />
          <Button icon={Save} disabled={change.isPending || !slot} onClick={() => change.mutate({ bookingId: tour.id, body: { action: 'RESCHEDULE', ...slotParts(slot) } }, { onSuccess: () => setMoving(false) })}>Move tour</Button>
        </div>}
        <Failed error={change.error} />
        <ThreadToggle base="/leasing/team" subjectType="LEASING_TOUR" subjectId={tour.id} />
      </div>
      {tour.canChange && <div className="item-row">
        <Button icon={CalendarPlus} variant="secondary" aria-expanded={moving} onClick={() => setMoving(!moving)}>Move</Button>
        <Button icon={CircleSlash} variant="secondary" disabled={change.isPending} onClick={() => change.mutate({ bookingId: tour.id, body: { action: 'CANCEL' } })}>Cancel tour</Button>
      </div>}
    </li>
  )
}

export function DeskToursPage() {
  const ask = useHelpAboutPictures()
  const q = useDeskTours()
  const book = useDeskBook()
  const [params] = useSearchParams()
  const [chosen, setLead] = useState(params.get('lead') ?? '')
  const [slot, setSlot] = useState('')
  const [party, setParty] = useState('1')
  return (
    <Load q={q}>
      {(d) => {
        const lead = d.leads.find((l) => l.leadId === chosen)
        return (
          <>
            <Card labelledBy="dt-h">
              <h2 id="dt-h">Book a tour</h2>
              <div className="form-flow">
                <SelectField label="For" value={lead?.leadId ?? ''} emptyLabel="Choose a lead" options={d.leads.map((l) => ({ value: l.leadId, label: `${l.givenName}, ${l.propertyName}` }))} onChange={(v) => { setLead(v); setSlot('') }} />
                {lead && <>
                  <SlotField propertyId={lead.propertyId} value={slot} onChange={setSlot} />
                  <SelectField label="Party size" value={party} options={['1', '2', '3', '4'].map((n) => ({ value: n, label: n }))} onChange={setParty} />
                  <Button icon={CalendarPlus} disabled={book.isPending || !slot} onClick={() => book.mutate({ leadId: lead.leadId, body: { ...slotParts(slot), partySize: Number(party) } }, { onSuccess: () => setSlot('') })}>Book</Button>
                </>}
                {book.isSuccess && <p role="status">Booked. Nothing was sent.</p>}
                <Failed error={book.error} />
              </div>
            </Card>
            <Picture id="leasing-desk-tours" data={tourCalendarPicture(d)} points={[]} onAsk={ask} />
            {d.tours.length === 0 ? <p className="muted">No tours ahead.</p> : <ul className="family-tasks">{d.tours.map((t) => <TourItem key={t.id} tour={t} />)}</ul>}
            <p className="muted">{d.note}</p>
          </>
        )
      }}
    </Load>
  )
}

function Escalation({ item }: { item: DeskEscalation }) {
  const save = useDeskHandle()
  const [reply, setReply] = useState('')
  const [gap, setGap] = useState(false)
  const mayReply = item.contactChoice !== 'NONE'
  return (
    <li id={escalationRowId(item.id)} className="family-task">
      <div>
        <strong>{item.from}: {item.topicLabel}</strong> <Badge tone={item.handled ? 'good' : item.overdue ? 'warn' : 'neutral'}>{item.handled ? 'Handled' : item.overdue ? 'Overdue' : 'Waiting'}</Badge>
        <p className="muted">{item.propertyName}, {day(item.createdAtUtc)}. {item.kind === 'CALLBACK' ? 'Callback request' : 'Question'}. {mayReply ? `Reply by ${item.contactChoice.toLowerCase()}.` : 'Asked for no follow-up.'}</p>
        {item.note && <p>{item.note}</p>}
        {item.approvedAnswer && <details><summary>Approved answer on this topic</summary><p>{item.approvedAnswer}</p></details>}
        {item.reply && <p><strong>Reply recorded: </strong>{item.reply}</p>}
        {item.knowledgeGap && <p className="muted">Marked as a gap in the approved answers.</p>}
        {!item.handled && <div className="form-flow">
          {mayReply && <Field label="Reply (recorded, not sent)" maxLength={300} value={reply} onChange={(e) => setReply(e.target.value)} />}
          <label className="choice"><input type="checkbox" checked={gap} onChange={(e) => setGap(e.target.checked)} /><span>The approved answers did not cover this</span></label>
          <Button icon={Check} disabled={save.isPending} onClick={() => save.mutate({ escalationId: item.id, body: { reply: reply || null, knowledgeGap: gap } })}>Mark handled</Button>
          <Failed error={save.error} />
        </div>}
      </div>
      {item.leadId && <div className="family-task__when"><LinkButton icon={Eye} variant="secondary" to={deskRoute('timeline', item.leadId)}>Lead</LinkButton></div>}
    </li>
  )
}

export function DeskEscalationPage() {
  const ask = useHelpAboutPictures()
  const q = useDeskEscalations()
  return (
    <Load q={q}>
      {(d) => <><Picture id="leasing-desk-escalations" data={escalationSplitPicture(d)} points={[]} onAsk={ask} />{d.items.length === 0 ? <Banner kind="info" title="Nothing handed over"><p>No questions or callbacks at your properties.</p></Banner> : <ul className="family-tasks">{d.items.map((i) => <Escalation key={i.id} item={i} />)}</ul>}<p className="muted">{d.note}</p></>}
    </Load>
  )
}

export function DeskActivityPage() {
  const ask = useHelpAboutPictures()
  const q = useDeskActivity()
  return (
    <Load q={q}>
      {(d) => (
        <>
          {d.items.length === 0 && <p className="muted">You have saved nothing yet.</p>}
          <Picture id="leasing-desk-activity" data={activityTimelinePicture(d)} points={[]} onAsk={ask} />
          <ul className="family-tasks">{d.items.map((i, n) => <li key={`${i.atUtc}-${i.reference}-${i.what}`} id={savedRowId(n)} className="family-task"><div><strong>{i.what}</strong><p className="muted">{i.leadName}, {i.propertyName}. {day(i.atUtc)}. Reference {i.reference}.</p></div><div className="family-task__when"><Badge tone="good">{i.state}</Badge></div></li>)}</ul>
          <p className="muted">{d.note}</p>
        </>
      )}
    </Load>
  )
}

export function DeskQualityPage() {
  const ask = useHelpAboutPictures()
  const q = useDeskQuality()
  return (
    <Load q={q}>
      {(d) => (
        <>
          <p>Leads you own: <strong>{d.owned}</strong>. Not yet replied to: <strong>{d.waitingReply}</strong>. Steps overdue: <strong>{d.overdueSteps}</strong>.</p>
          <Picture id="leasing-desk-measures" data={measureBarsPicture(d)} points={[]} onAsk={ask} />
          <ul className="family-tasks">
            {d.measures.map((m) => (
              <li key={m.code} id={measureRowId(m.code)} className="family-task"><div><strong>{m.title}</strong><p className="muted">{m.basis}{m.smallSample && m.value !== null ? ' Few cases, so read with care.' : ''}</p></div><div className="family-task__when"><strong>{measureText(m)}</strong></div></li>
            ))}
          </ul>
          <p className="muted">Last {d.windowDays} days. {d.note}</p>
        </>
      )}
    </Load>
  )
}
