import { useState } from 'react'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useHelpAboutPictures } from '../../../shared/visual/ui/useHelpAboutPictures'
import { bedTilesPicture, placeRowId, planBarsPicture, planRowId, searchBarsPicture } from '../domain/leasingPictures'
import { useForm, useWatch } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { Link, useSearchParams } from 'react-router'
import { isApiError } from '../../../shared/api/errors'
import type { LeasingPropertyDetail, PublicPropertySummary } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button, LinkButton } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { ErrorSummary, Field, SelectField } from '../../../shared/ui/Field'
import { ArrowLeft, Building2, CalendarPlus, CircleCheck, Columns2, MapPin, RefreshCw, Search, Send, X } from '../../../shared/ui/icons'
import { Skeleton } from '../../../shared/ui/Skeleton'
import {
  asOfText, availabilityWords, bedroomLabel, leadHeading, openBedsText, rateText, EMPTY_FILTER, EMPTY_LEAD, filterProperties, FOLLOW_UPS, isFiltered, leadSchema, resultCount, serverLeadErrors, termLabel, filterFromParams, filterToParams, matchReasons, leaseFitsTerm, FEATURE_LABELS, RENT_BANDS, ROOM_TYPES, TERM_CHOICES, type BrowseFilter, type LeadValues,
} from '../domain/leasingBrowse'
import { useLeadChallenge, useLeasingProperties, useLeasingProperty, useListingFees, useSubmitLead } from '../hooks/useLeasingPublic'
import { useConstituent } from '../hooks/constituentContext'
import { useShortlist } from '../hooks/useShortlist'
import { hasPlan, MAX_COMPARE, togglePlan } from '../domain/leasingShortlist'
import { DeviceSaveButton } from './LeasingShortlistButtons'
import { PropertyFacts } from './LeasingFacts'
import { SavePlaceButton } from './LeasingProspect'

const propertyRoute = (id: string) => `/leasing/property?property=${encodeURIComponent(id)}`

function Failed({ retry, what }: { retry: () => void; what: string }) {
  return (
    <Banner kind="warning" title={`${what} could not load`} action={<Button icon={RefreshCw} variant="secondary" onClick={retry}>Try again</Button>}>
      <p>The server could not be reached. Nothing was changed.</p>
    </Banner>
  )
}

function Amenities({ items }: { items: PublicPropertySummary['amenities'] }) {
  if (items.length === 0) return null
  return <ul className="leasing-chips" aria-label="Amenities">{items.map((a) => <li key={a.code}>{a.label}</li>)}</ul>
}

/** Find a place (LSG1, LSG2): every published property, filtered by words, amenities, bedrooms and whether beds look open. The status is an estimate; the property page has its date. */
export function LeasingSearchPage() {
  const q = useLeasingProperties()
  const [params, setParams] = useSearchParams()
  const ask = useHelpAboutPictures()
  const f = filterFromParams(params)
  const setF = (next: BrowseFilter) => setParams(filterToParams(next), { replace: true })
  if (q.isPending) return <Skeleton height="10rem" />
  if (q.isError || !q.data) return <Failed what="The properties" retry={() => void q.refetch()} />
  const d = q.data.data
  const shown = filterProperties(d.properties, f)
  const bedroomChoices = [...new Set(d.properties.flatMap((p) => p.bedroomOptions))].sort((a, b) => a - b)
  const toggle = (code: string) => setF({ ...f, amenities: f.amenities.includes(code) ? f.amenities.filter((a) => a !== code) : [...f.amenities, code] })
  return (
    <>
      <Card labelledBy="ls-find-h">
        <h2 id="ls-find-h">Find a place</h2>
        <p className="muted">{d.note}</p>
        <form role="search" onSubmit={(e) => e.preventDefault()}>
          <Field label="Property, university or area" type="search" value={f.text} onChange={(e) => setF({ ...f, text: e.target.value })} />
          <SelectField label="Bedrooms" value={f.bedrooms === null ? '' : String(f.bedrooms)} emptyLabel="Any" options={bedroomChoices.map((n) => ({ value: String(n), label: bedroomLabel(n) }))}
            onChange={(v) => setF({ ...f, bedrooms: v === '' ? null : Number(v) })} />
          <SelectField label="Moving in" value={f.term} emptyLabel="Any term" options={TERM_CHOICES} onChange={(v) => setF({ ...f, term: v as BrowseFilter['term'] })} />
          <SelectField label="Bedroom" value={f.roomType} emptyLabel="Private or shared" options={ROOM_TYPES} onChange={(v) => setF({ ...f, roomType: v as BrowseFilter['roomType'] })} />
          <SelectField label="Rent up to, per bed a month" value={f.maxRent === null ? '' : String(f.maxRent)} emptyLabel="Any" options={RENT_BANDS.map((n) => ({ value: String(n), label: `$${n}` }))}
            onChange={(v) => setF({ ...f, maxRent: v === '' ? null : Number(v) })} />
          <fieldset className="leasing-amenity-filter">
            <legend>Pets and access</legend>
            {Object.entries(FEATURE_LABELS).map(([code, label]) => (
              <label key={code} className="choice"><input type="checkbox" checked={f.features.includes(code)}
                onChange={() => setF({ ...f, features: f.features.includes(code) ? f.features.filter((x) => x !== code) : [...f.features, code] })} /><span>{label}</span></label>
            ))}
          </fieldset>
          <fieldset className="leasing-amenity-filter">
            <legend>Must have</legend>
            {d.amenityChoices.map((a) => (
              <label key={a.code} className="choice"><input type="checkbox" checked={f.amenities.includes(a.code)} onChange={() => toggle(a.code)} /><span>{a.label}</span></label>
            ))}
          </fieldset>
          <label className="choice"><input type="checkbox" checked={f.openOnly} onChange={() => setF({ ...f, openOnly: !f.openOnly })} /><span>Only places that look to have beds open</span></label>
          {isFiltered(f) && <Button icon={X} variant="secondary" onClick={() => setF(EMPTY_FILTER)}>Clear filters</Button>}
        </form>
        <p role="status" aria-live="polite">{resultCount(shown.length, d.properties.length)}</p>
      </Card>
      {shown.length > 0 && <Picture id="leasing-search" data={searchBarsPicture(shown)} points={[]} onAsk={ask} />}
      <ul className="leasing-results" aria-label="Properties">
        {shown.map((p) => (
          <li key={p.id} id={placeRowId(p.id)}>
            <Card labelledBy={`ls-${p.id}`}>
              <h3 id={`ls-${p.id}`}><Link to={propertyRoute(p.id)}>{p.name}</Link></h3>
              <p>{p.headline}</p>
              <p className="muted"><MapPin className="btn__icon" aria-hidden="true" /> {p.campusName}, {p.universityName}, {p.marketName}{p.walkNote ? `. ${p.walkNote}.` : ''}</p>
              <p className="muted">{p.bedroomOptions.length > 0 ? p.bedroomOptions.map(bedroomLabel).join(', ') : 'Floor plans to come'}{p.openedYear ? `. Opened ${p.openedYear}.` : ''}</p>
              <p><strong>{availabilityWords(p.availabilityStatus)}</strong> <span className="muted">(an estimate; see the property for its date)</span></p>
              <Amenities items={p.amenities} />
              {matchReasons(p, f).length > 0 && <p className="muted">Why this matches: {matchReasons(p, f).join('; ')}.</p>}
              <DeviceSaveButton propertyId={p.id} name={p.name} />
            </Card>
          </li>
        ))}
      </ul>
    </>
  )
}

function FloorPlans({ d }: { d: LeasingPropertyDetail }) {
  const [list, change] = useShortlist()
  const [term, setTerm] = useState<BrowseFilter['term']>('')
  const ask = useHelpAboutPictures()
  if (d.floorPlans.length === 0) return <p>No floor plans are listed for this property yet.</p>
  const a = d.availability
  const codes = d.floorPlans.filter((fp) => leaseFitsTerm(fp.leaseMonths, term)).map((fp) => fp.code)
  return (
    <>
      <p className="muted" role="note">{a.termLabel}. {asOfText(a)}. {a.confidenceLabel}.</p>
      <SelectField label="Moving in" value={term} emptyLabel="Any term" options={TERM_CHOICES} onChange={(v) => setTerm(v as BrowseFilter['term'])} />
      {term === 'SPRING' && <p role="status">The open-bed estimate is for {a.termLabel} only. For a Spring start, ask a person what is open.</p>}
      <p className="muted">You rent a bed, not a whole apartment.</p>
      {codes.length > 0 && (
        <>
          <Picture id="leasing-plan-rent" data={planBarsPicture(d, codes, term !== 'SPRING')} points={[]} onAsk={ask} />
          <Picture id="leasing-plan-beds" data={bedTilesPicture(d, codes)} points={[]} onAsk={ask} />
        </>
      )}
      <ul className="leasing-plans" aria-label="Floor plans">
        {d.floorPlans.filter((fp) => leaseFitsTerm(fp.leaseMonths, term)).map((fp) => {
          const x = a.plans.find((p) => p.floorPlanCode === fp.code)
          const ref = { propertyId: d.id, planCode: fp.code }
          const chosen = hasPlan(list, ref)
          return (
            <li key={fp.code} id={planRowId(fp.code)}>
              <strong>{fp.name}</strong> {bedroomLabel(fp.bedrooms)}, {fp.bathrooms} {fp.bathrooms === 1 ? 'bathroom' : 'bathrooms'}, {fp.bedsPerUnit} {fp.bedsPerUnit === 1 ? 'bed' : 'beds'} in each unit
              {fp.roomType && <><br />{fp.roomType === 'PRIVATE' ? 'Private bedroom' : 'Shared bedroom'}{fp.leaseMonths.length > 0 && `. Leases of ${fp.leaseMonths.join(', ')} months`}</>}
              {x && term !== 'SPRING' && <><br />{openBedsText(x)}. {rateText(x)}.</>}
              <br />
              <Button icon={Columns2} variant="secondary" aria-pressed={chosen} disabled={!chosen && list.plans.length >= MAX_COMPARE} onClick={() => change((s) => togglePlan(s, ref))}>
                {chosen ? 'Remove from comparison' : 'Compare'}
              </Button>
            </li>
          )
        })}
      </ul>
      {list.plans.length > 0 && <p><LinkButton icon={Columns2} to="/leasing/compare" variant="secondary">Compare {list.plans.length} of {MAX_COMPARE}</LinkButton></p>}
      <p className="muted">{a.rateBasis}</p>
    </>
  )
}

/** The lead form: consent at its current wording, a follow-up choice, and a simulated bot check. Nothing is sent to anyone; the receipt says so. */
/** Fees on every lease, beside the rent. Nothing shows when none is recorded. */
function ListingFees({ propertyId }: { propertyId: string }) {
  const fees = useListingFees(propertyId).data?.data ?? []
  if (fees.length === 0) return null
  return (
    <>
      <h3>Monthly fees on every lease, on top of rent</h3>
      <ul>{fees.map((f) => <li key={f.label}>{f.label}: ${f.monthlyAmount.toFixed(2)} a month</li>)}</ul>
    </>
  )
}

function LeadForm({ d, terms }: { d: LeasingPropertyDetail; terms: readonly string[] }) {
  const challenge = useLeadChallenge(true)
  const submit = useSubmitLead()
  const [receipt, setReceipt] = useState<string | null>(null)
  const { register, handleSubmit, setError, setValue, control, formState: { errors } } = useForm<LeadValues>({ resolver: zodResolver(leadSchema), defaultValues: EMPTY_LEAD })
  const term = useWatch({ control, name: 'moveInTerm' })
  const followUp = useWatch({ control, name: 'followUp' })
  const [trap, setTrap] = useState('')
  const c = challenge.data?.data
  // Set by a campaign landing page (LSG16), so the form keeps where the visitor came from.
  const [params] = useSearchParams()
  const send = (v: LeadValues) => {
    if (!c) return
    submit.mutate({
      propertyId: d.id, givenName: v.givenName, email: v.email, phone: v.phone === '' ? null : v.phone, followUp: v.followUp, moveInTerm: v.moveInTerm === '' ? null : v.moveInTerm,
      consent: v.consent, consentVersion: c.consentVersion, challenge: c.token, website: trap,
      campaignCode: params.get('c'), variant: params.get('v'),
    }, {
      onSuccess: (r) => setReceipt(r.data.message),
      onError: (e) => {
        for (const [field, message] of Object.entries(serverLeadErrors(isApiError(e) ? e.fieldErrors : undefined))) if (field !== 'challenge') setError(field as keyof LeadValues, { message })
        void challenge.refetch()
      },
    })
  }
  if (receipt) return <Banner kind="success" title="Your interest is saved"><p>{receipt}</p></Banner>
  const problems = [errors.givenName?.message, errors.email?.message, errors.phone?.message, errors.followUp?.message, errors.consent?.message].filter((x): x is string => !!x)
  const sv = submit.isError ? (isApiError(submit.error) ? (serverLeadErrors(submit.error.fieldErrors).challenge ?? (submit.error.code === 'invalid' ? '' : submit.error.message)) : 'That did not work and nothing was saved. Try again.') : ''
  return (
    <Card labelledBy="ls-lead-h">
      <h2 id="ls-lead-h">{leadHeading(d.name, d.availability.action)}</h2>
      <p className="muted">{d.availabilityNote}</p>
      {challenge.isError && <Failed what="The form" retry={() => void challenge.refetch()} />}
      <ErrorSummary title="Please fix the following" errors={[...problems, ...(sv ? [sv] : [])]} />
      <form onSubmit={(e) => void handleSubmit(send)(e)} noValidate>
        <Field label="First name" autoComplete="given-name" error={errors.givenName?.message} {...register('givenName')} />
        <Field label="Email address" inputMode="email" autoComplete="email" autoCapitalize="none" spellCheck={false} error={errors.email?.message} {...register('email')} />
        <SelectField label="Move-in term (optional)" value={term} emptyLabel="Not sure yet" options={terms.map((t) => ({ value: t, label: termLabel(t) }))} onChange={(v) => setValue('moveInTerm', v)} />
        <SelectField label="How should we follow up?" value={followUp} options={FOLLOW_UPS} onChange={(v) => setValue('followUp', v as LeadValues['followUp'])} />
        {followUp === 'PHONE' && <Field label="Phone number" inputMode="tel" autoComplete="tel" error={errors.phone?.message} {...register('phone')} />}
        <div aria-hidden="true" style={{ position: 'absolute', left: '-10000px', width: 1, height: 1, overflow: 'hidden' }}>
          <label>Leave this empty<input type="text" aria-label="Leave this empty" tabIndex={-1} autoComplete="off" value={trap} onChange={(e) => setTrap(e.target.value)} /></label>
        </div>
        <label className="choice"><input type="checkbox" {...register('consent')} /><span>{c?.consentText ?? 'Loading the wording…'}</span></label>
        {errors.consent?.message && <p role="alert" className="field__error">{errors.consent.message}</p>}
        <p className="muted">A simulated check keeps automated forms out. It stays quiet for a person who waits a few seconds before sending.</p>
        <Button icon={Send} type="submit" block disabled={submit.isPending || !c}>{submit.isPending ? 'Saving…' : 'Leave my interest'}</Button>
      </form>
    </Card>
  )
}

/** One property (LSG1, LSG2): words, amenities, floor plans with an estimate of open beds and the published rent (each dated), and the lead form. */
export function LeasingPropertyPage() {
  const [params] = useSearchParams()
  const id = params.get('property')
  const list = useLeasingProperties()
  const q = useLeasingProperty(id)
  const { signedIn } = useConstituent()
  if (!id) {
    return (
      <Card labelledBy="ls-pick-h">
        <h2 id="ls-pick-h">Choose a property</h2>
        {list.isPending && <Skeleton height="6rem" />}
        {list.isError && <Failed what="The properties" retry={() => void list.refetch()} />}
        {list.data && <ul>{list.data.data.properties.map((p) => <li key={p.id}><Link to={propertyRoute(p.id)}>{p.name}</Link>, {p.universityName}</li>)}</ul>}
      </Card>
    )
  }
  if (q.isPending) return <Skeleton height="10rem" />
  if (q.isError || !q.data) {
    const missing = isApiError(q.error) && q.error.code === 'notFound'
    return missing
      ? <Banner kind="warning" title="We could not find that property"><p>Choose another from the list. Nothing was changed.</p><p><Link to="/leasing"><ArrowLeft className="btn__icon" aria-hidden="true" /> Back to the list</Link></p></Banner>
      : <Failed what="The property" retry={() => void q.refetch()} />
  }
  const d = q.data.data
  return (
    <>
      <Card labelledBy="ls-prop-h">
        <h2 id="ls-prop-h"><Building2 className="btn__icon" aria-hidden="true" /> {d.name}</h2>
        <p><strong>{d.headline}</strong></p>
        <p>{d.summary}</p>
        <p className="muted"><MapPin className="btn__icon" aria-hidden="true" /> {d.campusName}, {d.universityName}, {d.marketName}{d.walkNote ? `. ${d.walkNote}.` : ''}</p>
        <Amenities items={d.amenities} />
        <h3>Floor plans, open beds and rent</h3>
        <p><strong>{d.availability.statusLabel}</strong></p>
        <FloorPlans d={d} />
        <ListingFees propertyId={d.id} />
        <p className="muted"><Search className="btn__icon" aria-hidden="true" /> {d.availabilityNote}</p>
      </Card>
      <p><LinkButton icon={CalendarPlus} variant="secondary" to={`/leasing/tour?property=${encodeURIComponent(d.id)}`}>Book a staffed tour</LinkButton></p>
      <PropertyFacts d={d} />
      {signedIn ? <SavePlaceButton propertyId={d.id} name={d.name} /> : <DeviceSaveButton propertyId={d.id} name={d.name} />}
      <LeadForm d={d} terms={list.data?.data.terms ?? []} />
      <p className="muted"><CircleCheck className="btn__icon" aria-hidden="true" /> A prospect is not a resident: leaving your interest creates no account and no application.</p>
    </>
  )
}
