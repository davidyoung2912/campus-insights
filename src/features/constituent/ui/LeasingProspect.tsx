import { useState } from 'react'
import { Picture } from '../../../shared/visual/ui/Picture'
import { useHelpAboutPictures } from '../../../shared/visual/ui/useHelpAboutPictures'
import { applyStepsPicture, leadRowId, savedRingPicture, savedRowId, savedTimelinePicture, verifyStepsPicture } from '../domain/leasingPictures'
import { useForm, useWatch } from 'react-hook-form'
import { zodResolver } from '@hookform/resolvers/zod'
import { Link } from 'react-router'
import { isApiError } from '../../../shared/api/errors'
import type { ProspectData } from '../../../shared/api/types'
import { Banner } from '../../../shared/ui/Banner'
import { Button, LinkButton } from '../../../shared/ui/Button'
import { Card } from '../../../shared/ui/Card'
import { ErrorSummary, Field, SelectField } from '../../../shared/ui/Field'
import { ArrowRight, CircleCheck, Handshake, KeyRound, ListChecks, RefreshCw, Save, Send, ShieldCheck, Smartphone, Trash2, Ban } from '../../../shared/ui/icons'
import { Skeleton } from '../../../shared/ui/Skeleton'
import { codeSchema, contactSchema, formatDay, FOLLOW_UP_WORDS, handoffTone, leadLine, REPORT_WORDS, savedSummary, serverProspectErrors, verificationSummary, type CodeValues, type ContactValues } from '../domain/leasingProspect'
import { FOLLOW_UPS } from '../domain/leasingBrowse'
import { useConfirmVerification, useForgetDetails, useNotePlace, useSavePreferences, useHandOff, useLeasingProspect, useRemovePlace, useReportApplication, useSaveContact, useSavePlace, useStartVerification } from '../hooks/useLeasingProspect'
import { LABEL_MAX, NOTE_MAX } from '../domain/leasingShortlist'
import { DeviceSaveButton } from './LeasingShortlistButtons'

function Failed({ retry }: { retry: () => void }) {
  return (
    <Banner kind="warning" title="Your page could not load" action={<Button icon={RefreshCw} variant="secondary" onClick={retry}>Try again</Button>}>
      <p>The server could not be reached. Nothing was changed.</p>
    </Banner>
  )
}

/** A short failure sentence for a write: the server's own words for a conflict, a plain line otherwise. */
const failure = (e: unknown): string => (isApiError(e) && e.code !== 'invalid' ? e.message : 'That did not work and nothing was saved. Try again.')

function VerifyChannel({ channel, verified }: { channel: 'EMAIL' | 'PHONE'; verified: boolean }) {
  const start = useStartVerification()
  const confirm = useConfirmVerification()
  const [phone, setPhone] = useState('')
  const { register, handleSubmit, setError, reset, formState: { errors } } = useForm<CodeValues>({ resolver: zodResolver(codeSchema), defaultValues: { code: '' } })
  const label = channel === 'EMAIL' ? 'Email address' : 'Phone number'
  const sent = start.data?.data
  const send = () => start.mutate({ channel, phone: channel === 'PHONE' ? phone : undefined })
  const check = (v: CodeValues) => confirm.mutate({ channel, code: v.code }, {
    onSuccess: () => { reset(); start.reset() },
    onError: (e) => { const m = serverProspectErrors(isApiError(e) ? e.fieldErrors : undefined).code; if (m) setError('code', { message: m }) },
  })
  if (verified) return <p><CircleCheck className="btn__icon" aria-hidden="true" /> {label} verified.</p>
  const problem = start.isError ? failure(start.error) : confirm.isError && !(isApiError(confirm.error) && confirm.error.code === 'invalid') ? failure(confirm.error) : ''
  const startErrors = start.isError && isApiError(start.error) ? serverProspectErrors(start.error.fieldErrors) : {}
  return (
    <div>
      <h3>{label}</h3>
      {channel === 'PHONE' && <Field label="Phone number" inputMode="tel" autoComplete="tel" value={phone} onChange={(e) => setPhone(e.target.value)} error={startErrors.phone} />}
      <p><Button icon={Send} variant="secondary" disabled={start.isPending || (channel === 'PHONE' && phone.trim() === '')} onClick={send}>{sent ? 'Send another code' : 'Send me a code'}</Button></p>
      {problem && <p role="alert" className="field__error">{problem}</p>}
      {sent && (
        <>
          <Banner kind="info" title="Simulated message"><p>{sent.simulatedMessage}</p><p className="muted">{sent.note}</p></Banner>
          <form onSubmit={(e) => void handleSubmit(check)(e)} noValidate>
            <Field label="Six-digit code" inputMode="numeric" autoComplete="one-time-code" maxLength={6} error={errors.code?.message} {...register('code')} />
            <Button icon={KeyRound} type="submit" disabled={confirm.isPending}>{confirm.isPending ? 'Checking…' : 'Verify'}</Button>
          </form>
        </>
      )}
    </div>
  )
}

/** Me: what separates a verified prospect from a visitor. The code is a simulated message on screen; nothing is sent. */
export function LeasingVerifyCard() {
  const q = useLeasingProspect()
  const ask = useHelpAboutPictures()
  if (q.isPending) return <Skeleton height="6rem" />
  if (q.isError || !q.data) return <Failed retry={() => void q.refetch()} />
  const d = q.data.data
  return (
    <>
    <Picture id="leasing-verify" data={verifyStepsPicture(d)} points={[]} onAsk={ask} />
    <Card labelledBy="ls-verify-h">
      <h2 id="ls-verify-h"><ShieldCheck className="btn__icon" aria-hidden="true" /> {d.statusLabel}</h2>
      <p>{verificationSummary(d)}</p>
      <VerifyChannel channel="EMAIL" verified={d.emailVerified} />
      {d.emailVerified && (d.contact?.phoneVerified
        ? <p><Smartphone className="btn__icon" aria-hidden="true" /> Phone number {d.contact.phoneMasked} verified.</p>
        : <VerifyChannel channel="PHONE" verified={false} />)}
      <p className="muted">A prospect is not a resident. Verifying creates no lease, no application and no resident account.</p>
    </Card>
    </>
  )
}

function ContactForm({ d }: { d: ProspectData }) {
  const save = useSaveContact()
  const [done, setDone] = useState(false)
  const current = d.contact
  const { register, handleSubmit, setError, setValue, control, formState: { errors } } = useForm<ContactValues>({
    resolver: zodResolver(contactSchema), defaultValues: { followUp: (current?.followUp ?? 'EMAIL') as ContactValues['followUp'], phone: '', consent: false },
  })
  const followUp = useWatch({ control, name: 'followUp' })
  const send = (v: ContactValues) => {
    setDone(false)
    save.mutate({ followUp: v.followUp, phone: v.phone === '' ? null : v.phone, consent: v.consent, consentVersion: d.consentVersion }, {
      onSuccess: () => setDone(true),
      onError: (e) => { for (const [f, m] of Object.entries(serverProspectErrors(isApiError(e) ? e.fieldErrors : undefined))) setError(f as keyof ContactValues, { message: m }) },
    })
  }
  const problems = [errors.followUp?.message, errors.phone?.message, errors.consent?.message].filter((x): x is string => !!x)
  const sv = save.isError && !(isApiError(save.error) && save.error.code === 'invalid') ? failure(save.error) : ''
  return (
    <Card labelledBy="ls-contact-h">
      <h2 id="ls-contact-h">How we may contact you</h2>
      {current
        ? <p>Saved: <strong>{FOLLOW_UP_WORDS[current.followUp] ?? current.followUp}</strong>, under consent wording {current.consentVersion} on {formatDay(current.consentAtUtc.slice(0, 10))}.{!current.consentCurrent && ' The wording has changed, so please read it and save again.'}</p>
        : <p className="muted">No choice saved yet.</p>}
      {!d.emailVerified && <Banner kind="info" title="Verify your email address first"><p>Choices are saved only for a verified address. Do that on the Me page.</p><p><LinkButton icon={ShieldCheck} to="/leasing/me" variant="secondary">Go to Me</LinkButton></p></Banner>}
      <ErrorSummary title="Please fix the following" errors={[...problems, ...(sv ? [sv] : [])]} />
      <form onSubmit={(e) => void handleSubmit(send)(e)} noValidate>
        <SelectField label="How should we follow up?" value={followUp} options={FOLLOW_UPS} onChange={(v) => setValue('followUp', v as ContactValues['followUp'])} />
        {followUp === 'PHONE' && <Field label="Phone number" inputMode="tel" autoComplete="tel" error={errors.phone?.message} {...register('phone')} />}
        <label className="choice"><input type="checkbox" {...register('consent')} /><span>{d.consentText}</span></label>
        {errors.consent?.message && <p role="alert" className="field__error">{errors.consent.message}</p>}
        <Button icon={Save} type="submit" disabled={save.isPending || !d.emailVerified}>{save.isPending ? 'Saving…' : 'Save my choice'}</Button>
        {done && <p role="status">Saved.</p>}
      </form>
    </Card>
  )
}

/** The person's own label and note on a saved place (LSG9). */
function PlaceNote({ propertyId, name, label, note }: { propertyId: string; name: string; label: string; note: string }) {
  const save = useNotePlace()
  const [l, setL] = useState(label)
  const [n, setN] = useState(note)
  return (
    <form onSubmit={(e) => { e.preventDefault(); save.mutate({ propertyId, label: l || null, note: n || null }) }}>
      <Field label={`Label for ${name}`} maxLength={LABEL_MAX} value={l} onChange={(e) => setL(e.target.value)} />
      <Field label={`Note on ${name}`} maxLength={NOTE_MAX} value={n} onChange={(e) => setN(e.target.value)} />
      <Button icon={Save} type="submit" variant="secondary" disabled={save.isPending || (l === label && n === note)}>Save note</Button>
      {save.isError && <p role="alert" className="field__error">{failure(save.error)}</p>}
    </form>
  )
}

const PREFERRED_TERMS = [{ value: 'FALL', label: 'Fall' }, { value: 'SPRING', label: 'Spring' }, { value: 'FLEXIBLE', label: 'Flexible' }] as const

/** Me (LSG9): optional marketing consent, apart from tour and application messages, the preferred term, and deleting saved details. */
export function LeasingPreferencesCard() {
  const q = useLeasingProspect()
  const save = useSavePreferences()
  const forget = useForgetDetails()
  const [confirming, setConfirming] = useState(false)
  const d = q.data?.data
  if (!d) return null
  const p = d.preferences
  const set = (marketingOptIn: boolean, preferredTerm: string | null) => save.mutate({ marketingOptIn, preferredTerm })
  return (
    <Card labelledBy="ls-pref-h">
      <h2 id="ls-pref-h">News and preferences</h2>
      <label className="choice">
        <input type="checkbox" checked={p.marketingOptIn} disabled={save.isPending || (!d.emailVerified && !p.marketingOptIn)} onChange={(e) => set(e.target.checked, p.preferredTerm ?? null)} />
        <span>Send me news and offers. This is separate from messages about a tour or an application, and you can turn it off at any time.</span>
      </label>
      {p.marketingChangedAtUtc && <p className="muted">Changed {formatDay(p.marketingChangedAtUtc.slice(0, 10))}. Nothing is sent in this demonstration.</p>}
      <SelectField label="Preferred move-in term" value={p.preferredTerm ?? ''} emptyLabel="Not sure yet" options={PREFERRED_TERMS} onChange={(v) => set(p.marketingOptIn, v || null)} />
      {save.isError && <p role="alert" className="field__error">{failure(save.error)}</p>}
      <h3>Delete my saved details</h3>
      <p className="muted">{p.retentionNote}</p>
      {!confirming
        ? <p><Button icon={Trash2} variant="secondary" onClick={() => setConfirming(true)}>Delete my saved details</Button></p>
        : (
          <p className="row">
            <Button icon={Trash2} variant="danger" disabled={forget.isPending} onClick={() => forget.mutate(undefined, { onSuccess: () => setConfirming(false) })}>Yes, delete them</Button>
            <Button icon={Ban} variant="secondary" onClick={() => setConfirming(false)}>No, keep them</Button>
          </p>
        )}
      {forget.isError && <p role="alert" className="field__error">{failure(forget.error)}</p>}
    </Card>
  )
}

/** Saved choices (LSG5): contact choice, saved places and the earlier leads linked to a verified address. */
export function LeasingSavedPage() {
  const q = useLeasingProspect()
  const remove = useRemovePlace()
  const ask = useHelpAboutPictures()
  if (q.isPending) return <Skeleton height="10rem" />
  if (q.isError || !q.data) return <Failed retry={() => void q.refetch()} />
  const d = q.data.data
  return (
    <>
      {d.saved.length > 0 && <Picture id="leasing-saved" data={savedRingPicture(d)} points={[]} onAsk={ask} />}
      <Picture id="leasing-history" data={savedTimelinePicture(d)} points={[]} onAsk={ask} />
      <ContactForm d={d} />
      <Card labelledBy="ls-saved-h">
        <h2 id="ls-saved-h">Saved places</h2>
        <p className="muted">{savedSummary(d)} Save a place from its page under Browse.</p>
        {d.saved.length > 0 && (
          <ul className="family-tasks">
            {d.saved.map((s) => (
              <li key={s.propertyId} id={savedRowId(s.propertyId)} className="family-task">
                <div>
                  <strong>{s.propertyName}</strong><p className="muted">Saved {formatDay(s.savedAtUtc.slice(0, 10))}</p>
                  <PlaceNote key={`${s.label ?? ''}|${s.note ?? ''}`} propertyId={s.propertyId} name={s.propertyName} label={s.label ?? ''} note={s.note ?? ''} />
                </div>
                <div className="family-task__when">
                  <Link to={`/leasing/property?property=${encodeURIComponent(s.propertyId)}`}>Open</Link>
                  <Button icon={Trash2} variant="secondary" disabled={remove.isPending} onClick={() => remove.mutate(s.propertyId)}>Remove</Button>
                </div>
              </li>
            ))}
          </ul>
        )}
        {remove.isError && <p role="alert" className="field__error">{failure(remove.error)}</p>}
      </Card>
      <Card labelledBy="ls-leads-h">
        <h2 id="ls-leads-h">Where you first heard of us</h2>
        {!d.emailVerified
          ? <p className="muted">Once your email address is verified, an earlier interest left with it is linked here. Until then it is only text someone typed.</p>
          : d.leads.length === 0
            ? <p className="muted">No earlier interest was left with {d.emailMasked}.</p>
            : <ul>{d.leads.map((l, i) => <li key={`${l.propertyName}-${l.createdAtUtc}`} id={leadRowId(i)}>{leadLine(l)}. {l.sourceLabel}.</li>)}</ul>}
      </Card>
    </>
  )
}

/** A button on a property page for a verified prospect: keep this place. */
export function SavePlaceButton({ propertyId, name }: { propertyId: string; name: string }) {
  const q = useLeasingProspect()
  const save = useSavePlace()
  const remove = useRemovePlace()
  const d = q.data?.data
  if (!d) return null
  const kept = d.saved.some((s) => s.propertyId === propertyId)
  if (!d.emailVerified) {
    return (
      <>
        <DeviceSaveButton propertyId={propertyId} name={name} />
        <p className="muted"><ShieldCheck className="btn__icon" aria-hidden="true" /> <Link to="/leasing/me">Verify your email address</Link> to save this place to your account.</p>
      </>
    )
  }
  const err = save.isError ? failure(save.error) : ''
  return (
    <p>
      {kept
        ? <Button icon={Trash2} variant="secondary" disabled={remove.isPending} onClick={() => remove.mutate(propertyId)}>Remove from saved places</Button>
        : <Button icon={Save} variant="secondary" disabled={save.isPending} onClick={() => save.mutate(propertyId)}>Save this place</Button>}
      {err && <span role="alert" className="field__error"> {err}</span>}
    </p>
  )
}

/** Apply (LSG5): a hand-off to a simulated application page, its reported status and, when a lease is reported, the Campus Living invitation. */
export function LeasingApplyPage() {
  const q = useLeasingProspect()
  const handOff = useHandOff()
  const report = useReportApplication()
  const [choice, setChoice] = useState('')
  const ask = useHelpAboutPictures()
  if (q.isPending) return <Skeleton height="10rem" />
  if (q.isError || !q.data) return <Failed retry={() => void q.refetch()} />
  const d = q.data.data
  const h = d.handoff ?? null
  const open = h !== null && h.canReport.length > 0
  const propertyId = choice !== '' ? choice : d.saved[0]?.propertyId ?? ''
  return (
    <>
      <Picture id="leasing-apply" data={applyStepsPicture(d)} points={[]} onAsk={ask} />
      <Card labelledBy="ls-apply-h">
        <h2 id="ls-apply-h"><Handshake className="btn__icon" aria-hidden="true" /> Hand off to the application</h2>
        <p className="muted">{d.handoffNote}</p>
        {h ? (
          <>
            <p><strong>{h.propertyName}</strong>. Reference <code>{h.reference}</code>.</p>
            <p><span className={`family-badge family-badge--${handoffTone(h.status)}`}>{h.statusLabel}</span> {h.statusNote}</p>
            <p className="muted">Where you first heard of us, kept with it: {h.sourceLabel}. Handed off {formatDay(h.createdAtUtc.slice(0, 10))}.</p>
          </>
        ) : <p>You have not handed off an application.</p>}
        {!open && (
          <>
            {d.saved.length > 1 && <SelectField label="Which place?" value={propertyId} options={d.saved.map((s) => ({ value: s.propertyId, label: s.propertyName }))} onChange={setChoice} />}
            {d.applyBlocked && <Banner kind="info" title="Not ready yet"><p>{d.applyBlocked}</p><p><LinkButton icon={ListChecks} to="/leasing/apply/saved" variant="secondary">Saved choices</LinkButton></p></Banner>}
            <Button icon={ArrowRight} disabled={!d.canApply || handOff.isPending} onClick={() => handOff.mutate(propertyId || null)}>{handOff.isPending ? 'Handing off…' : 'Hand off (simulated)'}</Button>
            {handOff.isError && <p role="alert" className="field__error">{failure(handOff.error)}</p>}
          </>
        )}
      </Card>
      {open && h && (
        <Card labelledBy="ls-sim-h">
          <h2 id="ls-sim-h">Act as the application system</h2>
          <p className="muted">A status appears only when the application system reports one. In this demonstration these buttons are that system; no real screening, lease or payment exists.</p>
          <p className="row">
            {h.canReport.map((s) => <Button key={s} icon={s === 'LEASE_SIGNED' ? CircleCheck : ArrowRight} variant="secondary" disabled={report.isPending} onClick={() => report.mutate({ id: h.id, status: s })}>{REPORT_WORDS[s] ?? s}</Button>)}
          </p>
          {report.isError && <p role="alert" className="field__error">{failure(report.error)}</p>}
        </Card>
      )}
      {d.invitation && (
        <Card labelledBy="ls-inv-h">
          <h2 id="ls-inv-h">Your Campus Living invitation</h2>
          <p>Code <code>{d.invitation.code}</code> for {d.invitation.propertyName}, issued {formatDay(d.invitation.issuedAtUtc.slice(0, 10))}.</p>
          <p>{d.invitation.message}</p>
          <p className="muted">It carries: {d.invitation.carries.join(', ').toLowerCase()}.</p>
        </Card>
      )}
    </>
  )
}
