import { useState } from 'react'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useHelpAboutPictures } from '../../../shared/visual/ui/useHelpAboutPictures'
import { compareBarsPicture, compareRowId, planBarsPicture, planRowId } from '../domain/leasingPictures'
import { useQueries } from '@tanstack/react-query'
import { Link } from 'react-router'
import { getLeasingProperty } from '../../../shared/api/leasingPublicEndpoints'
import { isApiError } from '../../../shared/api/errors'
import { Banner } from '../../../shared/ui/Banner'
import { Button } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { Field, SelectField } from '../../../shared/ui/Field'
import { Save, Trash2 } from '../../../shared/ui/icons'
import { Skeleton } from '../../../shared/ui/Skeleton'
import { TableWrap } from '../../../shared/ui/TableWrap'
import { useConstituent } from '../hooks/constituentContext'
import { useLeasingProperties, useLeasingProperty } from '../hooks/useLeasingPublic'
import { useLeasingProspect, useNotePlace, useSavePlace } from '../hooks/useLeasingProspect'
import { useShortlist } from '../hooks/useShortlist'
import { asOfText, bedroomLabel, openBedsText, rateText } from '../domain/leasingBrowse'
import { LABEL_MAX, NOTE_MAX, setPlaceText, togglePlace, togglePlan } from '../domain/leasingShortlist'
import { PropertyFacts } from './LeasingFacts'

const propertyRoute = (id: string) => `/leasing/property?property=${encodeURIComponent(id)}`

/** Floor plans side by side, up to three, chosen on property pages. */
function ComparePlans() {
  const [list, change] = useShortlist()
  const ask = useHelpAboutPictures()
  const results = useQueries({ queries: list.plans.map((p) => ({ queryKey: ['leasing-public', 'property', p.propertyId], queryFn: ({ signal }: { signal: AbortSignal }) => getLeasingProperty(p.propertyId, signal), retry: false })) })
  const columns = list.plans.flatMap((ref, i) => {
    const d = results[i]?.data?.data
    const plan = d?.floorPlans.find((f) => f.code === ref.planCode)
    return d && plan ? [{ ref, d, plan, x: d.availability.plans.find((p) => p.floorPlanCode === ref.planCode) }] : []
  })
  const rows: { label: string; value: (c: (typeof columns)[number]) => string }[] = [
    { label: 'Property', value: (c) => c.d.name },
    { label: 'Bedrooms', value: (c) => bedroomLabel(c.plan.bedrooms) },
    { label: 'Bathrooms', value: (c) => String(c.plan.bathrooms) },
    { label: 'Beds in the unit', value: (c) => String(c.plan.bedsPerUnit) },
    { label: 'Your bedroom', value: (c) => (c.plan.roomType === 'PRIVATE' ? 'Private' : c.plan.roomType === 'SHARED' ? 'Shared' : 'Ask a person') },
    { label: 'Lease months', value: (c) => c.plan.leaseMonths.join(', ') || 'Ask a person' },
    { label: 'Published rent', value: (c) => (c.x ? rateText(c.x) : 'Price on request') },
    { label: 'Open beds', value: (c) => (c.x ? openBedsText(c.x) : 'Ask a person') },
    { label: 'As of', value: (c) => `${asOfText(c.d.availability)}, ${c.d.availability.termLabel}` },
  ]
  const chosen = columns.map((c) => ({ propertyId: c.d.id, code: c.plan.code, propertyName: c.d.name, planName: c.plan.name, rate: c.x?.monthlyRatePerBed }))
  return (
    <>
    {chosen.length > 0 && <Picture id="leasing-compare" data={compareBarsPicture(chosen)} points={[]} onAsk={ask} />}
    <Card labelledBy="ls-cmp-h">
      <h2 id="ls-cmp-h">Compare floor plans</h2>
      {list.plans.length === 0 && <p>Choose Compare on up to three floor plans. No details are needed, and the choice stays on this device.</p>}
      {results.some((r) => r.isPending) && <Skeleton height="8rem" />}
      {results.some((r) => r.isError) && <p role="alert" className="field__error">A chosen plan could not load.</p>}
      {columns.length > 0 && (
        <TableWrap>
          <table>
            <caption className="muted">Published information side by side. Nothing is added into a total.</caption>
            <thead><tr><th scope="col">Detail</th>{columns.map((c) => <th key={c.d.id + c.plan.code} id={compareRowId(c.d.id, c.plan.code)} scope="col">{c.plan.name}</th>)}</tr></thead>
            <tbody>
              {rows.map((r) => <tr key={r.label}><th scope="row">{r.label}</th>{columns.map((c) => <td key={c.d.id + c.plan.code}>{r.value(c)}</td>)}</tr>)}
              <tr><th scope="row">Remove</th>{columns.map((c) => <td key={c.d.id + c.plan.code}><Button icon={Trash2} variant="secondary" aria-label={`Remove ${c.plan.name} at ${c.d.name}`} onClick={() => change((s) => togglePlan(s, c.ref))}>Remove</Button></td>)}</tr>
            </tbody>
          </table>
        </TableWrap>
      )}
    </Card>
    </>
  )
}

/** A verified prospect can copy the device shortlist, with labels and notes, to their account. */
function KeepOnAccount() {
  const q = useLeasingProspect()
  const [list] = useShortlist()
  const save = useSavePlace()
  const note = useNotePlace()
  const [state, setState] = useState('')
  const d = q.data?.data
  if (!d) return null
  if (!d.emailVerified) return <p className="muted"><Link to="/leasing/me">Verify your email address</Link> to keep this shortlist with your account.</p>
  const keep = async () => {
    setState('')
    try {
      for (const p of list.places) {
        await save.mutateAsync(p.propertyId)
        if (p.label || p.note) await note.mutateAsync({ propertyId: p.propertyId, label: p.label || null, note: p.note || null })
      }
      setState('Added to your saved places.')
    } catch (e) {
      setState(isApiError(e) ? e.message : 'That did not work. Try again.')
    }
  }
  return (
    <>
      <p><Button icon={Save} disabled={list.places.length === 0 || save.isPending} onClick={() => void keep()}>Add them to my saved places</Button></p>
      <p role="status">{state}</p>
    </>
  )
}

/** Compare and shortlist (LSG9). Everything here works without leaving a detail. */
export function LeasingComparePage() {
  const [list, change] = useShortlist()
  const { signedIn, profile } = useConstituent()
  return (
    <>
      <ComparePlans />
      <Card labelledBy="ls-short-h">
        <h2 id="ls-short-h">Your shortlist</h2>
        <p className="muted">Kept on this device only. Labels and notes are yours.</p>
        {list.places.length === 0 && <p>Add a place from the list or a property page.</p>}
        <ul className="family-tasks">
          {list.places.map((p) => (
            <li key={p.propertyId} className="family-task">
              <div>
                <strong><Link to={propertyRoute(p.propertyId)}>{p.name}</Link></strong>
                <Field label={`Label for ${p.name}`} maxLength={LABEL_MAX} value={p.label} onChange={(e) => change((s) => setPlaceText(s, p.propertyId, e.target.value, p.note))} />
                <Field label={`Note on ${p.name}`} maxLength={NOTE_MAX} value={p.note} onChange={(e) => change((s) => setPlaceText(s, p.propertyId, p.label, e.target.value))} />
              </div>
              <div className="family-task__when"><Button icon={Trash2} variant="secondary" onClick={() => change((s) => togglePlace(s, p.propertyId, p.name))}>Remove</Button></div>
            </li>
          ))}
        </ul>
        {signedIn && (profile.code === 'verified' || profile.code === 'applicant') && <KeepOnAccount />}
      </Card>
    </>
  )
}

/** Availability and pricing (LSG9): one property's published rent, fees and utilities, each dated. */
export function LeasingPricingPage() {
  const list = useLeasingProperties()
  const [id, setId] = useState('')
  const q = useLeasingProperty(id || null)
  const ask = useHelpAboutPictures()
  if (list.isPending) return <Skeleton height="10rem" />
  if (list.isError || !list.data) return <Banner kind="warning" title="The properties could not load"><p>The server could not be reached. Nothing was changed.</p></Banner>
  const d = q.data?.data
  return (
    <>
      {d && d.availability.plans.length > 0 && <Picture id="leasing-pricing" data={planBarsPicture(d, d.availability.plans.map((x) => x.floorPlanCode), true)} points={[]} onAsk={ask} />}
      <Card labelledBy="ls-price-h">
        <h2 id="ls-price-h">Availability and pricing</h2>
        <SelectField label="Property" value={id} emptyLabel="Choose a property" options={list.data.data.properties.map((p) => ({ value: p.id, label: p.name }))} onChange={setId} />
        {id !== '' && q.isPending && <Skeleton height="6rem" />}
        {q.isError && <p role="alert" className="field__error">That property could not load.</p>}
        {d && (
          <>
            <p><strong>{d.availability.statusLabel}</strong>. {d.availability.termLabel}. {asOfText(d.availability)}. {d.availability.confidenceLabel}.</p>
            <ul>
              {d.availability.plans.map((x) => <li key={x.floorPlanCode} id={planRowId(x.floorPlanCode)}><strong>{d.floorPlans.find((f) => f.code === x.floorPlanCode)?.name ?? x.floorPlanCode}</strong>: {openBedsText(x)}. {rateText(x)}.</li>)}
            </ul>
            <p className="muted">{d.availability.rateBasis}</p>
            <p><Link to={propertyRoute(d.id)}>Open the property page</Link></p>
          </>
        )}
      </Card>
      {d && <PropertyFacts d={d} />}
    </>
  )
}
