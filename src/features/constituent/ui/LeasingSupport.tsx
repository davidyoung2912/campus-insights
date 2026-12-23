import { useState, type ReactNode } from 'react'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useHelpAboutPictures } from '../../../shared/visual/ui/useHelpAboutPictures'
import { callbackRowId, callbackTimelinePicture, costRowId, costSplitPicture, GUARANTOR_FLOW, handoverStepsPicture, moveInFlowPicture, noticeRowId, partyTilesPicture as supportPartyPicture, scopeTilesPicture, shareEndsPicture, sharedBarsPicture, sharedPlaceRowId, sharedTourPicture, supportNoticePicture } from '../domain/leasingSupporterPictures'
import { useForm, useWatch } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { isApiError } from '../../../shared/api/errors'
import type { SupporterHome, SupporterShare } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { ErrorSummary, Field, SelectField } from '../../../shared/ui/Field'
import { RefreshCw, Save, Send } from '../../../shared/ui/icons'
import { Skeleton } from '../../../shared/ui/Skeleton'
import { formatDay } from '../domain/familyTasks'
import { callbackSchema, FAMILY_FAQ, GUARANTOR_STEPS, usd, type CallbackValues } from '../domain/leasingSupport'
import { useLeasingProperties } from '../hooks/useLeasingPublic'
import { useAskCallback, useCostEstimate, useSaveParty, useSaveSupporterPreferences, useSupporterHome, useSupportProperty } from '../hooks/useLeasingSupport'

const day = (iso: string) => formatDay(iso.slice(0, 10))

function Failed({ error }: { error: unknown }) {
  return error ? <p role="alert" className="field__error">{isApiError(error) && error.code !== 'invalid' ? error.message : 'That did not work and nothing was saved. Check what you entered.'}</p> : null
}

function Home({ children }: { children: (d: SupporterHome) => ReactNode }) {
  const q = useSupporterHome()
  if (q.isPending) return <Skeleton height="8rem" />
  if (q.isError || !q.data)
    return (
      <Banner kind="warning" title="What is shared could not load" action={<Button icon={RefreshCw} variant="secondary" onClick={() => void q.refetch()}>Try again</Button>}>
        <p>{isApiError(q.error) && q.error.code === 'forbidden' ? 'Only a family supporter has these pages.' : 'The server could not be reached. Nothing was changed.'}</p>
      </Banner>
    )
  return <>{children(q.data.data)}<p className="muted">{q.data.data.note}</p></>
}

/** The marker every shared item carries: who shared it, what it covers and when it ends. */
function SharedBy({ share }: { share: SupporterShare }) {
  return <p><span className="family-badge family-badge--neutral">Shared by {share.sharedBy}</span> {share.scope.join(', ')}. Ends {day(share.expiresAtUtc)}.</p>
}

function Nothing({ what }: { what: string }) {
  return <Banner kind="info" title="Nothing shared"><p>{what} The student chooses what to share, and can stop it at any time.</p></Banner>
}

export function SupportTourPage() {
  const ask = useHelpAboutPictures()
  return (
    <Home>
      {(d) => {
        const shares = d.shares.filter((s) => s.tour)
        return shares.length === 0 ? <Nothing what="No tour is shared with you." /> : <><Picture id="leasing-shared-tour" data={sharedTourPicture(shares)} points={[]} onAsk={ask} />{shares.map((s) => (
          <Card key={s.id} labelledBy={`st-${s.id}`}>
            <h2 id={`st-${s.id}`}>{s.tour!.propertyName}</h2>
            <SharedBy share={s} />
            <p>{s.tour!.dayLabel} at {s.tour!.timeLabel}{s.tour!.hostName ? `, with ${s.tour!.hostName}` : ''}. Party of {s.tour!.partySize}.</p>
            <p className="muted">{s.tour!.meetingNote} You can view this tour but not change it.</p>
          </Card>
        ))}</>
      }}
    </Home>
  )
}

export function SupportShortlistPage() {
  const ask = useHelpAboutPictures()
  return (
    <Home>
      {(d) => d.shares.every((s) => s.places.length === 0) ? <Nothing what="No places are shared with you." /> : <><Picture id="leasing-shared-places" data={sharedBarsPicture(d.shares)} points={[]} onAsk={ask} />{d.shares.filter((s) => s.places.length > 0).map((s) => (
        <Card key={s.id} labelledBy={`sl-${s.id}`}>
          <h2 id={`sl-${s.id}`}>Places {s.sharedBy} shared</h2>
          <SharedBy share={s} />
          <ul className="family-tasks">
            {s.places.map((p) => (
              <li key={p.propertyId} id={sharedPlaceRowId(s.id, p.propertyId)} className="family-task">
                <div>
                  <strong>{p.propertyName}</strong>
                  <p className="muted">{p.headline} Near {p.campusName}.</p>
                  {p.fromMonthlyRate != null && <p>Published rent from {usd(p.fromMonthlyRate)} a month per bed.</p>}
                  {(p.label || p.note) && <p>{p.label && <strong>{p.label}: </strong>}{p.note}</p>}
                  {p.floorPlans.length > 0 && <p className="muted">Floor plans: {p.floorPlans.join(', ')}.</p>}
                </div>
              </li>
            ))}
          </ul>
        </Card>
      ))}</>}
    </Home>
  )
}

function PartyForm({ share, d }: { share: SupporterShare; d: SupporterHome }) {
  const save = useSaveParty()
  const [attendees, setAttendees] = useState(String(share.party?.attendees ?? 1))
  const [arrival, setArrival] = useState(share.party?.arrival ?? '')
  const [accessNeed, setNeed] = useState(share.party?.accessNeed ?? '')
  return (
    <Card labelledBy={`sp-${share.id}`}>
      <h2 id={`sp-${share.id}`}>{share.tour!.propertyName}, {share.tour!.dayLabel} {share.tour!.timeLabel}</h2>
      <SharedBy share={share} />
      <div className="form-flow">
        <SelectField label="How many people are coming with you, including you?" value={attendees} options={['1', '2', '3', '4'].map((n) => ({ value: n, label: n }))} onChange={setAttendees} />
        <SelectField label="How will you arrive?" value={arrival} emptyLabel="Rather not say" options={d.choices.arrivals.map((c) => ({ value: c.code, label: c.label }))} onChange={setArrival} />
        <SelectField label="Access need" value={accessNeed} emptyLabel="None" options={d.choices.accessNeeds.map((c) => ({ value: c.code, label: c.label }))} onChange={setNeed} />
        <p className="muted">Only the tour staff see this. Do not add anything about health beyond the choice above.</p>
        <Button icon={Save} disabled={save.isPending} onClick={() => save.mutate({ shareId: share.id, body: { attendees: Number(attendees), arrival: arrival || null, accessNeed: accessNeed || null } })}>Save</Button>
        {save.isSuccess && <p role="status">Saved.</p>}
        <Failed error={save.error} />
      </div>
    </Card>
  )
}

export function SupportPartyPage() {
  const ask = useHelpAboutPictures()
  return (
    <Home>
      {(d) => {
        const shares = d.shares.filter((s) => s.tour?.status === 'BOOKED')
        return shares.length === 0 ? <Nothing what="No upcoming tour is shared with you." /> : <><Picture id="leasing-party" data={supportPartyPicture(shares)} points={[]} onAsk={ask} />{shares.map((s) => <PartyForm key={s.id} share={s} d={d} />)}</>
      }}
    </Home>
  )
}

export function SupportNotesPage() {
  const ask = useHelpAboutPictures()
  return (
    <Home>
      {(d) => {
        const shares = d.shares.filter((s) => s.tourNotes || s.places.some((p) => p.floorPlans.length > 0))
        return shares.length === 0 ? <Nothing what="No notes or floor plans are shared with you." /> : <><Picture id="leasing-note-ends" data={shareEndsPicture(shares, (id) => `sn-${id}`)} points={[]} onAsk={ask} />{shares.map((s) => (
          <Card key={s.id} labelledBy={`sn-${s.id}`}>
            <h2 id={`sn-${s.id}`}>From {s.sharedBy}</h2>
            <SharedBy share={s} />
            {s.tourNotes && <p>{s.tourNotes}</p>}
            {s.places.filter((p) => p.floorPlans.length > 0).map((p) => <p key={p.propertyId}><strong>{p.propertyName}:</strong> {p.floorPlans.join(', ')}</p>)}
            <p className="muted">Staff notes are never shared.</p>
          </Card>
        ))}</>
      }}
    </Home>
  )
}

export function SupportPrivacyPage() {
  const ask = useHelpAboutPictures()
  return (
    <Home>
      {(d) => (
        <>
          {d.shares.length === 0 && <Nothing what="Nothing is shared with you." />}
          <Picture id="leasing-scope" data={scopeTilesPicture(d.shares)} points={[]} onAsk={ask} />
          <Picture id="leasing-share-ends" data={shareEndsPicture(d.shares, (id) => `sv-${id}`)} points={[]} onAsk={ask} />
          {d.shares.map((s) => (
            <Card key={s.id} labelledBy={`sv-${s.id}`}>
              <h2 id={`sv-${s.id}`}>Share from {s.sharedBy}</h2>
              <SharedBy share={s} />
              <p className="muted">Each day you open this is shown to {s.sharedBy}. Only they can stop it.</p>
            </Card>
          ))}
          <Card labelledBy="sv-never-h">
            <h2 id="sv-never-h">What you never see</h2>
            <ul><li>Application status, documents or messages</li><li>Leases, payments or resident records</li><li>Their contact details or anything they did not choose</li></ul>
            <p className="muted">Choosing to call yourself family does not give any more access.</p>
          </Card>
        </>
      )}
    </Home>
  )
}

function PropertyPicker({ value, onChange }: { value: string; onChange: (id: string) => void }) {
  const list = useLeasingProperties()
  return <SelectField label="Property" value={value} emptyLabel="Choose…" options={(list.data?.data.properties ?? []).map((p) => ({ value: p.id, label: p.name }))} onChange={onChange} />
}

export function SupportCostsPage() {
  const [propertyId, setProperty] = useState('')
  const [planCode, setPlan] = useState('')
  const [months, setMonths] = useState('')
  const [parking, setParking] = useState(false)
  const [pet, setPet] = useState(false)
  const property = useSupportProperty(propertyId)
  const p = property.data?.data
  const plan = p?.plans.find((x) => x.code === planCode)
  const estimate = useCostEstimate(propertyId, plan?.code ?? '', Number(months), parking, pet)
  const e = estimate.data?.data
  const ask = useHelpAboutPictures()
  return (
    <>
      <Card labelledBy="sc-h">
        <h2 id="sc-h">Estimate from published values</h2>
        <div className="form-flow">
          <PropertyPicker value={propertyId} onChange={(v) => { setProperty(v); setPlan(''); setMonths('') }} />
          {p && <SelectField label="Floor plan" value={planCode} emptyLabel="Choose…" options={p.plans.map((x) => ({ value: x.code, label: x.name }))} onChange={(v) => { setPlan(v); setMonths('') }} />}
          {plan && <SelectField label="Lease length" value={months} emptyLabel="Choose…" options={plan.leaseMonths.map((m) => ({ value: String(m), label: `${m} months` }))} onChange={setMonths} />}
          {plan && <label className="choice"><input type="checkbox" checked={parking} onChange={() => setParking(!parking)} /><span>Add a parking permit, where offered</span></label>}
          {plan && <label className="choice"><input type="checkbox" checked={pet} onChange={() => setPet(!pet)} /><span>Add the pet charge, where pets are allowed</span></label>}
        </div>
        <Failed error={property.error ?? estimate.error} />
      </Card>
      {e && e.lines.length > 0 && <Picture id="leasing-costs" data={costSplitPicture(e)} points={[]} onAsk={ask} />}
      {e && (
        <Card labelledBy="sc-est-h">
          <h2 id="sc-est-h">Estimate: {usd(e.estimateTotal)}</h2>
          <p className="muted">{e.propertyName}, {e.planName}, {e.months} months.{e.rateAsOf ? ` Rent published as of ${formatDay(e.rateAsOf)}.` : ''}</p>
          <ul className="family-tasks">
            {e.lines.map((l, i) => <li key={l.label} id={costRowId(i)} className="family-task"><div><strong>{l.label}</strong><p className="muted">{l.basis}</p></div><span>{usd(l.amount)}</span></li>)}
          </ul>
          {e.deposit != null && <p>Security deposit, not in the estimate: {usd(e.deposit)}.</p>}
          {e.notIncluded.length > 0 && <p>Also not included: {e.notIncluded.join(' ')}</p>}
          <p className="muted">{e.note}</p>
        </Card>
      )}
      {p && (
        <Card labelledBy="sc-facts-h">
          <h2 id="sc-facts-h">Published fees and policies</h2>
          <p className="muted">{p.rateBasis}</p>
          <ul className="family-tasks">
            {p.facts.filter((f) => ['FEE', 'DEPOSIT', 'UTILITY', 'PARKING', 'PETS'].includes(f.topic)).map((f) => (
              <li key={f.code} className="family-task"><div><strong>{f.label}</strong><p className="muted">{f.detail} Reviewed {formatDay(f.reviewedOn)}.</p></div>{f.amount != null && <span>{usd(f.amount)}{f.period === 'MONTHLY' ? ' a month' : ' once'}</span>}</li>
            ))}
          </ul>
        </Card>
      )}
    </>
  )
}

export function SupportFaqPage() {
  return (
    <Card labelledBy="sf-h">
      <h2 id="sf-h">Family questions</h2>
      {FAMILY_FAQ.map((a) => <details key={a.question}><summary>{a.topic}: {a.question}</summary><p>{a.answer}</p></details>)}
    </Card>
  )
}

export function SupportGuarantorPage() {
  const ask = useHelpAboutPictures()
  return (
    <>
    <Picture id="leasing-guarantor" data={GUARANTOR_FLOW} points={[]} onAsk={ask} />
    <Card labelledBy="sg-h">
      <h2 id="sg-h">How a guarantor usually works</h2>
      <Banner kind="info" title="For information only"><p>Reading this makes nobody a guarantor and shows no applicant’s tasks.</p></Banner>
      <ol>{GUARANTOR_STEPS.map((s) => <li key={s.title}><strong>{s.title}.</strong> {s.detail}</li>)}</ol>
    </Card>
    </>
  )
}

export function SupportMoveInPage() {
  const [propertyId, setProperty] = useState('')
  const property = useSupportProperty(propertyId)
  const g = property.data?.data.moveIn
  const ask = useHelpAboutPictures()
  return (
    <>
      <Card labelledBy="sm-h">
        <h2 id="sm-h">Move-in travel and logistics</h2>
        <PropertyPicker value={propertyId} onChange={setProperty} />
        <Failed error={property.error} />
      </Card>
      {g && <Picture id="leasing-move-in" data={moveInFlowPicture(g)} points={[]} onAsk={ask} />}
      {property.data && (g ? (
        <Card labelledBy="sm-g-h">
          <h2 id="sm-g-h">{property.data.data.propertyName}</h2>
          <h3>Arriving</h3><p>{g.arrival}</p>
          <h3>Parking</h3><p>{g.parking}</p>
          <h3>Unloading</h3><p>{g.loading}</p>
          <h3>Nearby</h3><p>{g.services}</p>
          <p className="muted">Reviewed {formatDay(g.reviewedOn)}. No personal appointment or checklist has been shared with you.</p>
        </Card>
      ) : <Banner kind="info" title="No guide yet"><p>Ask the leasing team about moving in here.</p></Banner>)}
    </>
  )
}

function CallbackForm({ d }: { d: SupporterHome }) {
  const ask = useAskCallback()
  const list = useLeasingProperties()
  const linkable = d.shares.filter((s) => s.allowsCallbackLink)
  const { register, handleSubmit, setValue, control, reset, formState: { errors } } = useForm<CallbackValues>({
    resolver: zodResolver(callbackSchema), defaultValues: { propertyId: '', topic: '', note: '', preference: 'EMAIL', phone: '', linkShareId: '' },
  })
  const [propertyId, topic, preference, linkShareId] = useWatch({ control, name: ['propertyId', 'topic', 'preference', 'linkShareId'] })
  const problems = [errors.propertyId?.message, errors.topic?.message, errors.note?.message, errors.phone?.message].filter((x): x is string => !!x)
  const send = (v: CallbackValues) => ask.mutate(
    { propertyId: v.propertyId, topic: v.topic, note: v.note || null, preference: v.preference, phone: v.preference === 'PHONE' ? v.phone : null, linkShareId: v.linkShareId || null },
    { onSuccess: () => reset() })
  return (
    <Card labelledBy="sk-h">
      <h2 id="sk-h">Ask for a callback</h2>
      <form onSubmit={(e) => void handleSubmit(send)(e)} noValidate className="form-flow">
        <ErrorSummary title="Please fix the following" errors={problems} />
        <SelectField label="Property" value={propertyId} emptyLabel="Choose…" options={(list.data?.data.properties ?? []).map((p) => ({ value: p.id, label: p.name }))} onChange={(v) => setValue('propertyId', v)} />
        <SelectField label="What is it about?" value={topic} emptyLabel="Choose…" options={d.choices.topics.map((c) => ({ value: c.code, label: c.label }))} onChange={(v) => setValue('topic', v)} />
        <Field label="Anything to add (optional)" maxLength={d.choices.noteMaxLength} error={errors.note?.message} {...register('note')} />
        <SelectField label="Reply by" value={preference} options={[{ value: 'EMAIL', label: 'Email (your account address)' }, { value: 'PHONE', label: 'Phone' }]} onChange={(v) => setValue('preference', v as CallbackValues['preference'])} />
        {preference === 'PHONE' && <Field label="Phone number" inputMode="tel" autoComplete="tel" error={errors.phone?.message} {...register('phone')} />}
        {linkable.length > 0 && <SelectField label="Link this to the student’s share? (optional)" value={linkShareId} emptyLabel="No, keep it mine" options={linkable.map((s) => ({ value: s.id, label: `Yes, ${s.sharedBy}’s share` }))} onChange={(v) => setValue('linkShareId', v)} />}
        <p className="muted">The team is told who you are and what you ask, never anything about the student’s application.</p>
        <Button icon={Send} type="submit" disabled={ask.isPending}>{ask.isPending ? 'Sending…' : 'Ask for a callback'}</Button>
        <Failed error={ask.error} />
        {ask.isSuccess && <p role="status">Recorded. No reply time is promised, and nothing is sent in this demonstration.</p>}
      </form>
    </Card>
  )
}

export function SupportContactPage() {
  const ask = useHelpAboutPictures()
  return (
    <Home>
      {(d) => (
        <>
          <CallbackForm d={d} />
          <Picture id="leasing-callbacks" data={callbackTimelinePicture(d.callbacks)} points={[]} onAsk={ask} />
          {d.callbacks.length > 0 && (
            <Card labelledBy="sk-mine-h">
              <h2 id="sk-mine-h">Your requests</h2>
              <ul className="family-tasks">{d.callbacks.map((c) => <li key={c.id} id={callbackRowId(c.id)} className="family-task"><div><strong>{c.topicLabel}, {c.propertyName}</strong><p className="muted">{day(c.createdAtUtc)}, reply by {c.preference.toLowerCase()}.{c.linked ? ' Linked to the student’s share.' : ''} {c.note}</p></div></li>)}</ul>
            </Card>
          )}
        </>
      )}
    </Home>
  )
}

function PreferencesForm({ d }: { d: SupporterHome }) {
  const save = useSaveSupporterPreferences()
  const [categories, setCategories] = useState(d.preferences.categories)
  const [channel, setChannel] = useState(d.preferences.channel)
  return (
    <Card labelledBy="sq-h">
      <h2 id="sq-h">Your notifications</h2>
      <div className="form-flow">
        <fieldset>
          <legend>Tell me about</legend>
          {d.choices.categories.map((c) => (
            <label key={c.code} className="choice"><input type="checkbox" checked={categories.includes(c.code)}
              onChange={() => setCategories(categories.includes(c.code) ? categories.filter((x) => x !== c.code) : [...categories, c.code])} /><span>{c.label}</span></label>
          ))}
        </fieldset>
        <SelectField label="By" value={channel} options={d.choices.channels.map((c) => ({ value: c.code, label: c.label }))} onChange={setChannel} />
        <p className="muted">You cannot subscribe to anything about an application. Nothing is sent in this demonstration.</p>
        <Button icon={Save} disabled={save.isPending} onClick={() => save.mutate({ categories, channel })}>Save</Button>
        {save.isSuccess && <p role="status">Saved.</p>}
        <Failed error={save.error} />
      </div>
    </Card>
  )
}

export function SupportNotificationsPage() {
  const ask = useHelpAboutPictures()
  return (
    <Home>
      {(d) => (
        <>
          <PreferencesForm d={d} />
          <Picture id="leasing-notices" data={supportNoticePicture(d)} points={[]} onAsk={ask} />
          <Card labelledBy="sq-log-h">
            <h2 id="sq-log-h">What would have been sent</h2>
            {d.notices.length === 0 ? <p className="muted">Nothing.</p> : <ul className="family-tasks">{d.notices.map((n, i) => <li key={`${n.category}-${n.date}-${n.text}`} id={noticeRowId(i)} className="family-task"><div><strong>{n.text}</strong><p className="muted">{formatDay(n.date)}, {n.channel.toLowerCase()}.</p></div></li>)}</ul>}
            {d.preferences.history.length > 0 && <details><summary>Your choices over time</summary><ul>{d.preferences.history.map((h) => <li key={h.changedAtUtc}>{day(h.changedAtUtc)}: {h.categories.length === 0 ? 'nothing' : h.categories.length + ' categories'} by {h.channel === 'EMAIL' ? 'email' : 'the app'}</li>)}</ul></details>}
          </Card>
        </>
      )}
    </Home>
  )
}

export function SupportFamilyPage() {
  const ask = useHelpAboutPictures()
  return (
    <Home>
      {(d) => (
        <>
          {d.shares.length === 0 && <Nothing what="Nothing is shared with you, so there is nothing to hand over." />}
          <Picture id="leasing-handover" data={handoverStepsPicture(d.shares)} points={[]} onAsk={ask} />
          {d.shares.map((s) => (
            <Card key={s.id} labelledBy={`sh-${s.id}`}>
              <div className="family-doc__head">
                <h2 id={`sh-${s.id}`}>Campus Family with {s.sharedBy}</h2>
                <span className={`family-badge family-badge--${s.family.status === 'READY' ? 'good' : 'neutral'}`}>{s.family.statusLabel}</span>
              </div>
              <p>{s.family.note}</p>
              {s.family.reference && <p className="muted">Reference {s.family.reference}.</p>}
            </Card>
          ))}
        </>
      )}
    </Home>
  )
}
